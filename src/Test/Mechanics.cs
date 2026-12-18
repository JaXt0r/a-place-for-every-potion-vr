using System.Text;
using Il2CppCodeBase.Components.Potions;
using Il2CppCodeBase.Components.Potions.Liquid;
using Il2CppCodeBase.Components.Slots;
using Il2CppCodeBase.Components.Vats;
using PotionVR.Hands;
using PotionVR.Rig;
using UnityEngine;

namespace PotionVR.Test
{
    /// <summary>Test diagnostics: the game's potion mechanics state (config, held row, vats, nearby bottles).</summary>
    internal static class Mechanics
    {
        public static string Liquid(LiquidContents c)
        {
            if (c == null)
                return "?";
            var sb = new StringBuilder("[");
            var units = c._units;
            for (var i = 0; units != null && i < units.Count; i++)
                sb.Append(i > 0 ? "," : "").Append(units[i].ToString());
            return sb.Append($"] {c.Count}/{c.Capacity}").ToString();
        }

        /// <summary>Log one potion's or vat's contents by uid.</summary>
        public static void Of(int uid)
        {
            foreach (var p in Object.FindObjectsByType<PotionFacade>(FindObjectsSortMode.None))
                if (p.Uid == uid)
                    Log.Msg($"[test] liquid {uid}: {p.name} label={p.Family} {Liquid(p.Contents)} at {p.transform.position} pourPhase={p.PourPhase.Value} raised={p.IsRaised}");
            foreach (var v in Object.FindObjectsByType<VatFacade>(FindObjectsSortMode.None))
                if (v.Uid == uid)
                    Log.Msg($"[test] liquid {uid}: vat {Liquid(v.Contents)} busy={v.IsBusy}");
        }

        public static void Dump(int nearby)
        {
            var hero = VRRig.Hero;
            if (hero == null) { Log.Msg("[test] mech: no hero"); return; }
            var picker = hero._picker;
            var cfg = picker._raiser != null ? picker._raiser._heroConfig : null;
            var sb = new StringBuilder("[test] mech:");
            if (cfg != null)
                sb.Append($"\n  config hand={cfg._handCapacity} apronUnlocked={cfg._apronUnlocked} apronRow={cfg._apronRowSize} autoRaise={cfg._autoRaiseOnGrab} raiseSurvivesPour={cfg._raiseSurvivesPour} shelvedPour={cfg._shelvedPourEnabled} autoShelve={cfg._autoShelveEnabled} grabReach={cfg._grabReach} slotReach={cfg._slotReach} vatReach={cfg._vatReach} dropReach={cfg._dropReach}");
            if (cfg != null && cfg._apronCapacityAtRank != null)
            {
                sb.Append("\n  apronCapacityAtRank=");
                for (var i = 0; i < cfg._apronCapacityAtRank.Length; i++)
                    sb.Append(i > 0 ? "," : "").Append(cfg._apronCapacityAtRank[i]);
            }
            sb.Append($"\n  hasHandRoom={picker.HasHandRoom} hasApronRoom={picker.HasApronRoom} apronCap={(picker._apron != null ? picker._apron.Capacity : -1)}");
            var d = AimTracker.Data;
            if (d != null)
            {
                sb.Append($"\n  pourMode={d.PourMode.Value} selected={d.SelectedIndex.Value} raised={(d.RaisedPotion.Value != null ? d.RaisedPotion.Value.name : "-")} aim={d.AimTarget.Value} confirm={d.ConfirmAimTarget.Value}");
                for (var i = 0; i < d.HeldPotions.Count; i++)
                {
                    var p = d.HeldPotions._innerList[i];
                    sb.Append($"\n  held[{i}] {p.name} uid={p.Uid} label={p.Family} {Liquid(p.Contents)} sealed={p.IsSealed}");
                }
                for (var i = 0; i < d.ApronPotions.Count; i++)
                {
                    var p = d.ApronPotions._innerList[i];
                    sb.Append($"\n  apron[{i}] {p.name} uid={p.Uid} label={p.Family} {Liquid(p.Contents)}");
                }
            }
            var eye = VRRig.Camera != null ? VRRig.Camera.transform.position : hero.transform.position;
            foreach (var vat in Object.FindObjectsByType<VatFacade>(FindObjectsSortMode.None))
                sb.Append($"\n  vat uid={vat.Uid} {Diagnostics.Path(vat.transform)} at {vat.transform.position} dist={(vat.transform.position - eye).magnitude:F1} {Liquid(vat.Contents)} busy={vat.IsBusy}");

            var list = new System.Collections.Generic.List<(float, PotionFacade)>();
            foreach (var p in Object.FindObjectsByType<PotionFacade>(FindObjectsSortMode.None))
                if (!p.transform.IsChildOf(hero.transform))
                    list.Add(((p.transform.position - eye).magnitude, p));
            list.Sort((x, y) => x.Item1.CompareTo(y.Item1));
            for (var i = 0; i < list.Count && i < nearby; i++)
            {
                var p = list[i].Item2;
                var slot = p.GetComponentInParent<SlotFacade>();
                sb.Append($"\n  near {list[i].Item1:F1}m {p.name} uid={p.Uid} label={p.Family} {Liquid(p.Contents)} sealed={p.IsSealed} slot={(slot != null ? slot.name : "-")} layer={p.gameObject.layer} parent={(p.transform.parent != null ? Diagnostics.Path(p.transform.parent) : "-")} {p.CarryState.Value} upright={Vector3.Angle(p.transform.up, Vector3.up):F0}");
            }
            sb.Append($"\n  potions in scene: {list.Count}");

            // Shelved bottles with room, on the hero's floor, nearest first.
            var feet = hero.transform.position.y;
            var shelved = new System.Collections.Generic.List<(float, SlotFacade)>();
            foreach (var slot in Object.FindObjectsByType<SlotFacade>(FindObjectsSortMode.None))
            {
                var p = slot._potion;
                if (p == null || p.Contents == null || p.Contents.FreeSpace == 0)
                    continue;
                var y = slot.transform.position.y - feet;
                if (y < 0.2f || y > 2.3f)
                    continue;
                shelved.Add(((slot.transform.position - eye).magnitude, slot));
            }
            shelved.Sort((x, y) => x.Item1.CompareTo(y.Item1));
            for (var i = 0; i < shelved.Count && i < nearby; i++)
            {
                var p = shelved[i].Item2._potion;
                try { sb.Append($"\n  shelved {shelved[i].Item1:F1}m {p.name} uid={p.Uid} label={p.Family} {Liquid(p.Contents)} top={(p.Contents.IsEmpty ? "-" : p.Contents.TopFamily.ToString())} sealed={p.IsSealed}"); }
                catch (System.Exception e) { sb.Append($"\n  shelved {p.name}: {e.Message}"); }
            }
            Log.Msg(sb.ToString());
        }
    }
}
