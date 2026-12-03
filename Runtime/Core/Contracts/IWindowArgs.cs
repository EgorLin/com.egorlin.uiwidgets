namespace EgorLin.UIWidgets.Core
{
    public interface IWindowArgs<in TArgs>
    {
        void SetArgs(TArgs args);
    }
}
