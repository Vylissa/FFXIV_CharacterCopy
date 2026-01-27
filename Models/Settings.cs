namespace FFXIV_CharacterCopy.Models
{
    public class Settings
    {        
        public List<Character>? characters { get; set; } = null;
        public DocumentSettings? documentSettings { get; set; } = null;
        public List<PluginSettings>? pluginSettings { get; set; } = null;
    }

    public class Character
    {
        public string? characterId { get; set; } = null;
        public string? characterName { get; set; } = null;
        public string? gameDirectory { get; set; } = null;
        public string? documentsDirectory { get; set; } = null;
        public string? xivLauncherRoamingDirectory { get; set; } = null;
        public string? xivLauncherLocalDirectory { get; set; } = null;
        public bool isPrimary { get; set; } = false;
    }

    public class DocumentSettings
    {
        /// <summary>
        /// The list of recent /tell contacts. Binary format
        /// </summary>
        public bool acqEnabled { get; set; } = false;
        /// <summary>
        /// This stores your UI settings such as HUD layouts and window sizes. Binary format
        /// </summary>
        public bool addonEnabled { get; set; } = false;
        /// <summary>
        /// This stores your Character Settings. Plain text format.
        /// </summary>
        public bool commonEnabled { get; set; } = false;
        /// <summary>
        /// This stores Keyboard/Mouse Settings. Plain text format.
        /// </summary>
        public bool control0Enabled { get; set; } = false;
        /// <summary>
        /// This stores Gameplay Settings. Plain text format.
        /// </summary>
        public bool control1Enabled { get; set; } = false;
        /// <summary>
        /// This contains your Gear sets. Binary format.
        /// </summary>
        public bool gearsetEnabled { get; set; } = false;
        /// <summary>
        /// Unknown. Binary format.
        /// </summary>
        public bool gsEnabled { get; set; } = false;
        /// <summary>
        /// This contains the contents of your Hotbars, but not their positions or such. Binary format.
        /// </summary>
        public bool hotbarEnabled { get; set; } = false;
        /// <summary>
        /// Item search index, used when searching for similar items. Binary format.
        /// </summary>
        public bool itemFdrEnabled { get; set; } = false;
        /// <summary>
        /// This contains Inventory and Retainer item sort positions. Binary format.
        /// </summary>
        public bool itemOdrEnabled { get; set; } = false;
        /// <summary>
        /// This contains your Keybinds. Binary format.
        /// </summary>
        public bool keybindEnabled { get; set; } = false;
        /// <summary>
        /// This contains your Chat log filters. Binary format.
        /// </summary>
        public bool logFltrEnabled { get; set; } = false;
        /// <summary>
        /// This is your Macros. Binary format.
        /// </summary>
        public bool macroEnabled { get; set; } = false;
        /// <summary>
        /// This contains timers such as the retainer venture timer, possibly other stuff. Binary format.
        /// </summary>
        public bool uiSaveEnabled { get; set; } = false;
    }

    public class PluginSettings
    {
        public string? pluginDirectory { get; set; } = null;
        public string? pluginConfigFolder { get; set; } = null;
        public string? pluginConfigJson { get; set; } = null;
        public bool isEnabled { get; set; } = false;
    }
}
