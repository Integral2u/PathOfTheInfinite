namespace PathOfTheInfiniteCore.States
{
    public interface IBootStrapLoading
    {
        public Action? OnSkip { get; set; }
        public void SetProgress(float progress);
        //public void SetMessage(string message);
        public void SetEnabledSkip(bool enabled);
    }
}
