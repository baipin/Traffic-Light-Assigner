using Game.Modding;
using Game.Settings;
using TrafficLightAssigner.Data;

namespace TrafficLightAssigner
{
    public sealed class AssignmentSettings : ModSetting
    {
        public AssignmentSettings(IMod mod) : base(mod) { }

        [SettingsUIButton]
        [SettingsUIConfirmation("TLA.CONFIRM_CLEAR_SAVE")]
        [SettingsUIDisableByCondition(typeof(AssignmentSettings), nameof(NoCityLoaded))]
        public bool ClearSavedAssignments
        {
            set
            {
                if (value) AssignmentStore.ClearCurrentSave();
            }
        }

        public bool NoCityLoaded() => !AssignmentStore.CanEdit;

        public override void SetDefaults() { }
    }
}
