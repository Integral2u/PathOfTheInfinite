using System;
using System.Collections.Generic;
using System.Text;

namespace PathOfTheInfiniteCore.Interaction
{
    public class ChoiceState
    {
        public string Prompt { get; set; } = string.Empty;
        public List<ChoiceOption> Options { get; set; } = [];
    }
}
