using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;

namespace MpDifficulty;

/// <summary>
/// Neow offers relics only when a run has no modifiers, so the mod's modifiers are left out of
/// that count. With a vanilla modifier also ticked, Neow behaves as it does in vanilla.
/// </summary>
[HarmonyPatch]
public static class NeowPatch
{
    private static readonly MethodInfo ModifierCount =
        AccessTools.PropertyGetter(typeof(IReadOnlyCollection<ModifierModel>), nameof(IReadOnlyCollection<ModifierModel>.Count));

    private static IEnumerable<MethodBase> TargetMethods() =>
    [
        AccessTools.Method(typeof(Neow), "GenerateInitialOptions"),
        AccessTools.PropertyGetter(typeof(Neow), nameof(Neow.InitialDescription)),
    ];

    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpile(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        int replaced = 0;
        foreach (CodeInstruction instruction in instructions)
        {
            if (instruction.Calls(ModifierCount))
            {
                replaced++;
                instruction.opcode = OpCodes.Call;
                instruction.operand = AccessTools.Method(typeof(NeowPatch), nameof(VanillaModifierCount));
            }
            yield return instruction;
        }
        if (replaced != 1) Godot.GD.PushWarning($"[MpDifficulty] Neow patch expected one modifier count in {original.Name}, found {replaced}");
    }

    public static int VanillaModifierCount(IReadOnlyCollection<ModifierModel> modifiers) =>
        modifiers.Count(m => m.GetType().Assembly != typeof(NeowPatch).Assembly);
}
