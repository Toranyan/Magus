namespace magus.combat
{
    /// <summary>A set of elements, as a bit mask. Used for the statuses a target carries.</summary>
    public readonly struct ElementSet
    {
        private readonly int _bits;

        private ElementSet(int bits)
        {
            _bits = bits;
        }

        public static ElementSet Empty => new ElementSet(0);

        public static ElementSet Of(params Element[] elements)
        {
            var set = Empty;
            foreach (var element in elements)
            {
                set = set.With(element);
            }
            return set;
        }

        public bool IsEmpty => _bits == 0;

        public bool Has(Element element) => (_bits & (1 << (int)element)) != 0;

        public ElementSet With(Element element) => new ElementSet(_bits | (1 << (int)element));

        public ElementSet Without(Element element) => new ElementSet(_bits & ~(1 << (int)element));
    }
}
