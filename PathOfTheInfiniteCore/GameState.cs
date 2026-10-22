using System;
using System.Collections.Generic;
using System.Text;

namespace PathOfTheInfiniteCore
{
    public enum GameState
    {
        BOOTSTRAP, //Inital boot strap check config and loads appropriatly
        BOOTSTRAP_LOADING, //load models and continue to menu. if no models slight pause for consitancy. Have Cancel button to skip loading.
        MAIN_MENU,
        DOWNLOAD_DEFAULT_MODEL,
        NEW_GAME,
        START_GAME,
        EXIT
    }
} 
