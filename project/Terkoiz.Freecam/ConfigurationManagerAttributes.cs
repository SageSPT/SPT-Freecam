using System;

namespace Terkoiz.Freecam
{
    /// <summary>
    /// Duck-typed attributes read by BepInEx.ConfigurationManager to customize how config entries are displayed.
    /// </summary>
    internal sealed class ConfigurationManagerAttributes
    {
        public string Category;
        public string DispName;
        public string Description;
        public int? Order;
    }
}
