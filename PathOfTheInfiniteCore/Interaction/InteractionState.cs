using System;
using System.Collections.Generic;
using System.Text;

namespace PathOfTheInfiniteCore.Interaction
{
    public enum InteractionState
    {
        PROLOGUE, //Generating story still
        GENERATING, //Generating story still
        CHOICE, //making a choice
        RESULT, //showing the outcome of the chosen action
        BATTLE, //In a battle with
        SHOP,   //In a shop with
        CHANCE  //Betting

    }
}
