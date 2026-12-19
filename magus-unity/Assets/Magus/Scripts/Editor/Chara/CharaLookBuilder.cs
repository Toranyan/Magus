using System.Collections.Generic;
using System.IO;
using magus.chara;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace magus.editor
{
    /// <summary>
    /// Magus > Chara > Use Mage Model And Toon Look: puts the KayKit Mage (Models/mage, CC0) into
    /// the player prefab in place of the old model, with an animator controller made for it, and moves
    /// every unit prefab's renderers onto Magus/Toon Lit (one toon material per source material,
    /// keeping its texture and color). The old player model is switched off, not deleted.
    /// Rerunning is safe.
    /// </summary>
    public static class CharaLookBuilder
    {
        private const string MageFbx = "Assets/Magus/Models/mage/Mage.fbx";
        private const string MageTexture = "Assets/Magus/Models/mage/mage_texture.png";
        private const string OutFolder = "Assets/Magus/Art/Chara/";
        private const string PlayerPrefab = "Assets/Magus/Prefabs/Player/Prefabs/Player.prefab";
        private const string UnitsFolder = "Assets/Magus/Addressables/Prefabs/Units";
        private const string MageName = "MageModel";

        /// <summary>The Mage's height in the world, about the old model's.</summary>
        private const float PlayerHeight = 1.7f;

        private static readonly string[] LoopClips = { "Idle", "Walking_A", "Running_A", "Spellcasting" };

        [MenuItem("Magus/Chara/Use Mage Model And Toon Look")]
        public static void Run()
        {
            ArtImport.EnsureFolder(OutFolder);
            ArtImport.EnsureFolder(OutFolder + "Materials/");
            ImportMage();
            var controller = MageController();
            var mageMaterial = Toon(OutFolder + "Materials/toon_mage.mat", ArtImport.Texture(MageTexture, repeat: false), Color.white);

            SwapPlayerModel(controller, mageMaterial);

            int changed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { UnitsFolder }))
            {
                changed += ToonPrefab(AssetDatabase.GUIDToAssetPath(guid));
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[CharaLookBuilder] Player uses the Mage; {changed} unit prefabs moved to Magus/Toon Lit.");
        }

        // ---- The Mage ----

        private static void ImportMage()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(MageFbx);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = true;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.loopTime = System.Array.IndexOf(LoopClips, clip.name) >= 0;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        private static AnimationClip Clip(string name)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(MageFbx))
            {
                if (asset is AnimationClip clip && clip.name == name && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }
            Debug.LogWarning($"[CharaLookBuilder] Mage.fbx has no clip {name}.");
            return null;
        }

        /// <summary>The parameters ModelController drives: Speed (0–1, the move input) and Alive.</summary>
        private static AnimatorController MageController()
        {
            string path = OutFolder + "mage.controller";
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Alive", AnimatorControllerParameterType.Bool);
            var parameters = controller.parameters;
            parameters[1].defaultBool = true;
            controller.parameters = parameters;

            var machine = controller.layers[0].stateMachine;
            var locomotion = controller.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(Clip("Idle"), 0f);
            tree.AddChild(Clip("Walking_A"), 0.35f);
            tree.AddChild(Clip("Running_A"), 1f);
            machine.defaultState = locomotion;

            var death = machine.AddState("Death");
            death.motion = Clip("Death_A");
            var toDeath = machine.AddAnyStateTransition(death);
            toDeath.AddCondition(AnimatorConditionMode.IfNot, 0f, "Alive");
            toDeath.duration = 0.1f;
            toDeath.canTransitionToSelf = false;
            var back = death.AddTransition(locomotion);
            back.AddCondition(AnimatorConditionMode.If, 0f, "Alive");
            back.duration = 0.1f;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void SwapPlayerModel(AnimatorController controller, Material material)
        {
            var root = PrefabUtility.LoadPrefabContents(PlayerPrefab);
            try
            {
                var model = root.GetComponentInChildren<ModelController>(true);
                var so = new SerializedObject(model);
                var oldAnimator = so.FindProperty("_animator").objectReferenceValue as Animator;

                var existing = root.transform.Find(MageName);
                if (existing != null)
                {
                    Object.DestroyImmediate(existing.gameObject);
                }
                if (oldAnimator != null && oldAnimator.gameObject.name != MageName)
                {
                    oldAnimator.gameObject.SetActive(false);
                }

                var mageAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MageFbx);
                var mage = (GameObject)PrefabUtility.InstantiatePrefab(mageAsset, root.transform);
                mage.name = MageName;
                mage.transform.localPosition = Vector3.zero;
                mage.transform.localRotation = Quaternion.identity;
                mage.transform.localScale = Vector3.one;
                var bounds = RendererBounds(mage);
                if (bounds.size.y > 0.01f)
                {
                    mage.transform.localScale = Vector3.one * (PlayerHeight / bounds.size.y);
                }
                SetLayer(mage, root.layer);
                foreach (var renderer in mage.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = new Material[renderer.sharedMaterials.Length];
                    for (int i = 0; i < materials.Length; i++) materials[i] = material;
                    renderer.sharedMaterials = materials;
                }
                // The pack shows every prop by default (hats, wands, books): keep the wand, the hat and the body.
                foreach (var t in mage.GetComponentsInChildren<Transform>(true))
                {
                    if (t.GetComponent<Renderer>() == null) continue;
                    string n = t.name.ToLowerInvariant();
                    bool keep = n.Contains("mage") || n.Contains("body") || n.Contains("head") || n.Contains("arm") || n.Contains("leg")
                        || n.Contains("hat") || n.Contains("cape") || n.Contains("wand");
                    if (n.Contains("book") || n.Contains("staff") || n.Contains("spell")) keep = false;
                    t.gameObject.SetActive(keep);
                }

                var animator = mage.GetComponent<Animator>();
                if (animator == null) animator = mage.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.avatar = AvatarOf(MageFbx);
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                so.FindProperty("_animator").objectReferenceValue = animator;
                // The old model had a ragdoll; the Mage plays its death clip instead.
                so.FindProperty("_ragdollOnDeath").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Avatar AvatarOf(string path)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Avatar avatar) return avatar;
            }
            return null;
        }

        private static Bounds RendererBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return default;
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        private static void SetLayer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        // ---- Toon materials for every unit ----

        private static int ToonPrefab(string path)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            bool changed = false;
            try
            {
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) continue;
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        var source = materials[i];
                        if (source == null || source.shader.name.StartsWith("Magus/")) continue;
                        materials[i] = ToonFrom(source);
                        changed = true;
                    }
                    renderer.sharedMaterials = materials;
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return changed ? 1 : 0;
        }

        private static Material ToonFrom(Material source)
        {
            string name = "toon_" + string.Join("_", source.name.Split(Path.GetInvalidFileNameChars()));
            Texture texture = null;
            foreach (var prop in new[] { "_BaseMap", "_MainTex", "_BaseColorMap", "_Albedo" })
            {
                if (source.HasProperty(prop) && source.GetTexture(prop) != null)
                {
                    texture = source.GetTexture(prop);
                    break;
                }
            }
            var color = Color.white;
            foreach (var prop in new[] { "_BaseColor", "_Color" })
            {
                if (source.HasProperty(prop))
                {
                    color = source.GetColor(prop);
                    break;
                }
            }
            return Toon(OutFolder + "Materials/" + name + ".mat", texture, color);
        }

        private static Material Toon(string path, Texture texture, Color color)
        {
            var material = ArtImport.ShaderMaterial(path, "Magus/Toon Lit");
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_VertexColorStrength", 0f);
            material.SetFloat("_OutlineWidth", 2.5f);
            material.SetFloat("_AmbientStrength", 0.25f);
            material.SetFloat("_RimStrength", 0.25f);
            material.SetColor("_ShadeColor", new Color(0.66f, 0.66f, 0.88f));
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
