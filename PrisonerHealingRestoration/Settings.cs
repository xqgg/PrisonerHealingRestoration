using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace PrisonerHealingRestoration
{
    public class Settings : AttributeGlobalSettings<Settings>
    {
        public override string Id => "PrisonerHealingRestoration";
        public override string DisplayName => "Prisoner Healing Restoration";
        public override string FolderName => "PrisonerHealingRestoration";
        public override string FormatType => "json";

        [SettingPropertyBool("{=PHR_OnlyAffectPlayerClan_Name}Only Affect Player Clan",
            HintText = "{=PHR_OnlyAffectPlayerClan_Hint}When enabled, prisoner healing restoration only applies to the player clan's parties and settlements. Disable to apply to all factions.",
            Order = 1,
            RequireRestart = false)]
        [SettingPropertyGroup("{=PHR_Settings_Group}General")]
        public bool OnlyAffectPlayerClan { get; set; } = true;
    }
}
