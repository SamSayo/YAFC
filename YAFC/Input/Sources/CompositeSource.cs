namespace YAFC.Input.Sources
{
    public sealed class CompositeSource : IInputSource
    {
        private readonly IInputSource[] _sources;

        public CompositeSource(params IInputSource[] sources)
        {
            _sources = sources;
        }

        public ushort Down()
        {
            ushort mask = 0;

            foreach (var s in _sources)
                mask |= s.Down();

            return mask;
        }

        public ushort Pressed()
        {
            ushort mask = 0;

            foreach (var s in _sources)
                mask |= s.Pressed();

            return mask;
        }
    }
}
