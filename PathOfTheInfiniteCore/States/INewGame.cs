using PathOfTheInfiniteCore.World;
using System;
using System.Collections.Generic;
using System.Text;

namespace PathOfTheInfiniteCore.States
{
    public interface INewGame
    {
        public Action? OnCancel { get; set; }
        public Action<CharacterSheet> OnStart { get; set; }
    }
}
