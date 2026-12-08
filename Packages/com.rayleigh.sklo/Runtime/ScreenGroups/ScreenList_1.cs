using System.Collections;
using System.Collections.Generic;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.ScreenGroups
{
    /// <summary>
    /// Typed read-only view over the screen list of a group core.
    /// </summary>
    internal sealed class ScreenList<TScreen> : IReadOnlyList<TScreen> where TScreen : BaseScreen
    {
        private readonly IReadOnlyList<BaseScreen> _source;

        public ScreenList(IReadOnlyList<BaseScreen> source)
        {
            _source = source;
        }

        public int Count => _source.Count;

        public TScreen this[int index] => (TScreen)_source[index];

        public IEnumerator<TScreen> GetEnumerator()
        {
            for (var i = 0; i < _source.Count; i++)
                yield return (TScreen)_source[i];
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
