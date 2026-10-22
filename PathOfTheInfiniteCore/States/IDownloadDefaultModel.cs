using System;
using System.Collections.Generic;
using System.Text;

namespace PathOfTheInfiniteCore.States
{
    public interface IDownloadDefaultModel: IProgress
    {
        public Action? OnSkip { get; set; }        
        public void SetMessage(string message);
        public void SetEnabledSkip(bool enabled);
    }
}
