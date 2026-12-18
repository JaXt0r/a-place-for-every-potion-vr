using Il2Cpp;
using Il2CppCodeBase.Services.RuntimeDataService;
using PotionVR.Rig;

namespace PotionVR.Hands
{
    /// <summary>
    /// Follows what the game aims at, raises, holds (its player runtime data), polled once per frame. Used for
    /// haptics on hover change and by tests. (Patching the aim sensor's methods is not possible: their by-ref Il2Cpp
    /// parameters break Il2CppInterop's trampolines.)
    /// </summary>
    internal static class AimTracker
    {
        public static eAimTarget Target;
        public static eAimTarget Confirm;
        public static string Focused = "-";
        /// <summary>World position of the focused/aimed thing (NaN when none).</summary>
        public static UnityEngine.Vector3 FocusedPosition = new(float.NaN, 0f, 0f);
        public static string Raised = "-";
        public static int Held;
        public static ePourMode PourMode;

        /// <summary>The aimed thing changed (target kind or object).</summary>
        public static event System.Action Changed;
        /// <summary>The number of held potions changed (grab, shelve, drop, pour into the vat...).</summary>
        public static event System.Action<int, int> HeldChanged;

        static PlayerRuntimeData _data;
        static int _focusedId;
        static UnityEngine.Object _dataOwner;

        public static PlayerRuntimeData Data
        {
            get
            {
                var hero = VRRig.Hero;
                if (hero == null || hero._picker == null)
                    return null;
                if (_data == null || _dataOwner != hero)
                {
                    _data = hero._picker._runtimeDataService.Get<PlayerRuntimeData>();
                    _dataOwner = hero;
                }
                return _data;
            }
        }

        public static void Tick()
        {
            var d = Data;
            if (d == null)
                return;
            var target = d.AimTarget.Value;
            Confirm = d.ConfirmAimTarget.Value;
            PourMode = d.PourMode.Value;
            UnityEngine.Object focused = d.FocusedPotion.Value;
            if (focused == null) focused = d.AimedPotion.Value;
            if (focused == null) focused = d.FocusedSlot.Value;
            if (focused == null) focused = d.FocusedVat.Value;
            FocusedPosition = focused is UnityEngine.Component fc && fc != null ? fc.transform.position : new UnityEngine.Vector3(float.NaN, 0f, 0f);
            var raised = d.RaisedPotion.Value;
            Raised = raised != null ? raised.name : "-";

            var held = d.HeldPotions.Count;
            if (held != Held)
            {
                var before = Held;
                Held = held;
                HeldChanged?.Invoke(before, held);
            }

            var id = focused != null ? focused.GetInstanceID() : 0;
            if (target == Target && id == _focusedId)
                return;
            Target = target;
            _focusedId = id;
            Focused = focused != null ? focused.name : "-";
            Changed?.Invoke();
        }
    }
}
