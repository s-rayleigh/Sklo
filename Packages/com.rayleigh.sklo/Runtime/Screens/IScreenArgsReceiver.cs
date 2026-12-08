namespace Rayleigh.Sklo.Screens
{
    internal interface IScreenArgsReceiver
    {
        bool HasArgs { get; }

        /// <summary>
        /// Compares arguments with the arguments of another screen of the same type.
        /// </summary>
        bool ArgsEqual(IScreenArgsReceiver other);
    }
}
