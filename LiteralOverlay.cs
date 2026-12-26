using System;
using System.Collections.Generic;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria.Localization;
using Terraria.ModLoader;

namespace StarsAboveCNUltra;

// Only user-visible strings in the listed original methods. Never change an NPC ID,
// a localization key, a portrait asset path, a saved value or the dialogue's state.
internal static class LiteralOverlay
{
    private static readonly Dictionary<string, string> Words = new(StringComparer.Ordinal)
    {
        ["I'd like the full explanation."] = "请详细说说吧。",
        ["I'm good, thanks."] = "不用了，谢谢。",
        ["Critical cast!"] = "会心施法！",
        ["no target"] = "没有可选目标",
        [" crumbled under the weight of Living Dead."] = "没能挺过活死人的诅咒。",
        [" burnt to a crisp by continuing to move during Pyretic."] = "在高热状态下继续移动，结果被烧成了焦炭。",
        [" froze to death by staying still during Deep Freeze"] = "在深度冻结中一动不动，冻成了冰雕。",
        [" died beyond their world."] = "客死异星。",
        [" was lost in space."] = "迷失在茫茫星海。",
        [" drifted away from their home planet."] = "漂向了离故土越来越远的地方。",
        [" was brought to kneel beyond their world."] = "在异星倒下了。",
        [" died within another realm."] = "在另一个世界迎来了终点。",
        [" couldn't handle the vacuum of space."] = "没能在真空中活下来。",
        ["[c/9D9D9D:Locked: Obtain an Aspected Weapon]"] = "[c/9D9D9D:尚未解锁，先获得一件星相武器]",
        ["Arkhe Damage"] = "始基力伤害",
        ["Auric Damage"] = "金源伤害",
        ["Celestial Damage"] = "天体伤害",
        ["Chionic Damage"] = "超然伤害",
        ["Gadget Strength"] = "装置强度",
        ["Incarnation Damage"] = "化身伤害",
        ["Mystic Damage"] = "秘法伤害",
        ["Psychoment Damage"] = "情感伤害",
        ["Intro Dialogue"] = "初次见面（爱丝福德妮）",
        ["The Starfarer's introduction dialogue."] = "与星海旅者缔结契约。",
        ["Asphodene's intro dialogue."] = "与爱丝福德妮初次交谈。",
        ["Eridani's Intro Dialogue"] = "初次见面（埃里达妮）",
        ["Eridani's intro dialogue."] = "与埃里达妮初次交谈。",
        ["Perseus's introduction."] = "初识珀尔修斯。",
        ["Acquisition of the Astrolabe."] = "获得天体制图仪。",
        ["Defeat the Eye of Cthulhu."] = "击败克苏鲁之眼。",
        ["The Observatory's Introduction"] = "初访观星台",
        ["Explaining Cosmic Voyages and the Astrolabe."] = "了解寰宇之旅和天体制图仪。",
        ["Visit the Observatory."] = "前往极北之观星台。",
        ["Yojimbo, the lumenkin bounty hunter, makes his appearance."] = "流光眷族的赏金猎人佑今波登场。",
        ["Yojimbo's comments on the state of the galaxy."] = "佑今波对星系现状的看法。",
        ["Talk to Yojimbo during a Cosmic Voyage. (Random unlock)"] = "在寰宇之旅中与佑今波交谈（随机解锁）。",
        ["Garridine, the lupine machinist, makes her appearance."] = "狼族机械师嘉里丹妮登场。",
        ["Yojimbo: About the galaxy..."] = "佑今波谈星系",
        ["Yojimbo: About the Empire..."] = "佑今波谈帝国",
        ["Yojimbo: About the Ardor..."] = "佑今波谈亚铎",
        ["Vagrant Post-Battle (Asphodene)"] = "时空流浪者战后（爱丝福德妮）",
        ["Defeat the Vagrant of Space and Time. (Asphodene)"] = "击败时空流浪者（爱丝福德妮）",
        ["The Astrolabe (Asphodene)"] = "天体制图仪（爱丝福德妮）",
        ["Yojimbo's Introduction (Asphodene)"] = "初遇佑今波（爱丝福德妮）",
        ["Meet Yojimbo during a Cosmic Voyage. (Asphodene)"] = "在寰宇之旅中遇到佑今波（爱丝福德妮）",
        ["Garridine's Introduction (Asphodene)"] = "初遇嘉里丹妮（爱丝福德妮）",
        ["Meet Garridine during a Cosmic Voyage. (Asphodene)"] = "在寰宇之旅中遇到嘉里丹妮（爱丝福德妮）",
        ["Vagrant Post-Battle (Eridani)"] = "时空流浪者战后（埃里达妮）",
        ["Defeat the Vagrant of Space and Time. (Eridani)"] = "击败时空流浪者（埃里达妮）",
        ["The Astrolabe (Eridani)"] = "天体制图仪（埃里达妮）",
        ["Yojimbo's Introduction (Eridani)"] = "初遇佑今波（埃里达妮）",
        ["Meet Yojimbo during a Cosmic Voyage. (Eridani)"] = "在寰宇之旅中遇到佑今波（埃里达妮）",
        ["Garridine's Introduction (Eridani)"] = "初遇嘉里丹妮（埃里达妮）",
        ["Meet Garridine during a Cosmic Voyage. (Eridani)"] = "在寰宇之旅中遇到嘉里丹妮（埃里达妮）",
        ["'s body was broken, along with their limits."] = "突破了极限，身体却没撑住。",
        ["The Eye of Euthymia has 10 seconds left!"] = "雷罚恶曜之眼还剩10秒！",
        ["The Core of Flames has 5 seconds left!"] = "烈焰核心还剩5秒！",
        ["Boiling Blood has 5 seconds left!"] = "沸腾之血还剩5秒！",
        ["Liberation Blazing is ready to strike!"] = "解放烈焰已就绪！",
        ["The Timeframe vanishes..."] = "时序构造消失了……",
        ["Drops after the Vagrant of Space and Time is vanquished"] = "击败时空流浪者后掉落",
        ["Drops after the Moon Lord is vanquished"] = "击败月亮领主后掉落",
        [" was obliterated!"] = "被彻底抹去了！",
        ["The Stars Above Original Menu"] = "星海苍穹 · 经典主菜单",
        ["The Stars Above v2.0 Menu"] = "星海苍穹 · 2.0 主菜单",
        ["Blade Will activated!"] = "剑刃意志已发动！",
        ["Blasting Form"] = "炮击形态",
        ["Striking Form"] = "打击形态",
        ["Mystic Form"] = "秘法形态",
        ["Fully charged!"] = "充能完毕！",
        ["Black Enchantment!"] = "黑魔附魔！",
        ["White Enchantment!"] = "白魔附魔！",
        ["Dualcast!"] = "连续咏唱！",
        ["Prismatic Core acquired!"] = "获得棱晶核心！",
        ["The expanse around you begins to contract..."] = "你周围的空间开始收缩……",
        ["Active Subworld:"] = "当前子世界：",
        ["Position to Tile Coordinates:"] = "所在物块坐标：",
        ["Current tile:"] = "当前物块：",
        ["World height:"] = "世界高度：",
    };

    private static readonly (string Type, string Method)[] Sites =
    {
        ("StarsAbove.Dialogue.VNScenes", "SetupVNSystem"),
        ("StarsAbove.StarsAbovePlayer", "ProcessTriggers"),
        ("StarsAbove.StarsAbovePlayer", "PreUpdateBuffs"),
        ("StarsAbove.StarsAbovePlayer", "PreKill"),
        ("StarsAbove.UI.Starfarers.StellarArray", "MeleeAspectHover"),
        ("StarsAbove.UI.Starfarers.StellarArray", "RogueAspectHover"),
        ("StarsAbove.UI.Starfarers.StellarArray", "BardAspectHover"),
        ("StarsAbove.UI.Starfarers.StellarArray", "HealerAspectHover"),
        ("StarsAbove.UI.Starfarers.StellarArray", "ThrowerAspectHover"),
        ("StarsAbove.UI.Starfarers.StellarArray", "MagicAspectHover"),
        ("StarsAbove.UI.Starfarers.StellarArray", "RangedAspectHover"),
        ("StarsAbove.UI.Starfarers.StellarArray", "SummonAspectHover"),
        ("StarsAbove.Systems.ArkheDamageClass", "get_DisplayName"),
        ("StarsAbove.Systems.AuricDamageClass", "get_DisplayName"),
        ("StarsAbove.Systems.CelestialDamageClass", "get_DisplayName"),
        ("StarsAbove.Systems.ChionicDamageClass", "get_DisplayName"),
        ("StarsAbove.Systems.GadgetDamageClass", "get_DisplayName"),
        ("StarsAbove.Systems.IncarnationDamageClass", "get_DisplayName"),
        ("StarsAbove.Systems.MysticDamageClass", "get_DisplayName"),
        ("StarsAbove.Systems.PsychomentDamageClass", "get_DisplayName"),
        ("StarsAbove.Systems.ArchivePlayer", "PreUpdate"),
        ("StarsAbove.Systems.WeaponPlayer", "PreUpdateBuffs"),
        ("StarsAbove.Systems.WeaponPlayer", "KroniicPrincipality"),
        ("StarsAbove.NPCs.VagrantDrops", "GetConditionDescription"),
        ("StarsAbove.NPCs.MoonLordDrops", "GetConditionDescription"),
        ("StarsAbove.NPCs.AttackLibrary.AttackLibrary", "CastorEnrage"),
        ("StarsAbove.Menu.StarsAboveMainMenu", "get_DisplayName"),
        ("StarsAbove.Menu.StarsAboveMainMenu2", "get_DisplayName"),
        ("StarsAbove.Items.Weapons.Melee.CrimsonSakuraAlpha", "CanUseItem"),
        ("StarsAbove.Items.Weapons.Melee.Hullwrought", "CanUseItem"),
        ("StarsAbove.Items.Weapons.Melee.HullwroughtMKII", "CanUseItem"),
        ("StarsAbove.Items.Weapons.Melee.Hullwrought", "HoldItem"),
        ("StarsAbove.Items.Weapons.Melee.HullwroughtMKII", "HoldItem"),
        ("StarsAbove.Items.Weapons.Magic.RedMage", "HoldItem"),
        ("StarsAbove.Items.Weapons.Magic.RedMage", "Shoot"),
        ("StarsAbove.Items.Prisms.PrismaticCore", "OnPickup"),
        ("StarsAbove.Items.Consumables.MnemonicSigil", "UseItem"),
        ("StarsAbove.Items.Consumables.DebugPosition", "UseItem"),
    };

    private static string Translate(string original)
        => Language.ActiveCulture.Name == "zh-Hans" && original != null &&
           Words.TryGetValue(original, out string translated) ? translated : original;

    // The same English IDs select portrait textures. Only translate the name label's read.
    private static string Speaker(string name)
        => Language.ActiveCulture.Name == "zh-Hans" ? name switch {
            "Asphodene" => "爱丝福德妮", "Eridani" => "埃里达妮",
            "Andyer" => "安迪尔", "Garridine" => "嘉里丹妮",
            "Yojimbo" => "佑今波", "Perseus" => "珀尔修斯", _ => name
        } : name;

    internal static void Install(Mod owner, Mod original)
    {
        if (original.Version != new Version(2, 2, 0, 1))
        {
            owner.Logger.Info("Unverified StarsAbove version. Loading language tables only.");
            return;
        }
        int count = 0;
        foreach (var (type, name) in Sites)
            if (TryInstall(owner, original, type, name, false)) count++;
        bool speaker = TryInstall(owner, original, "StarsAbove.UI.VN.VN", "Update", true);
        owner.Logger.Info($"Localization sites installed {count}/{Sites.Length}, speaker label {speaker}");
    }

    private static bool TryInstall(Mod owner, Mod source, string type, string name, bool label)
    {
        try
        {
            const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Instance |
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            MethodInfo target = source.Code.GetType(type)?.GetMethod(name, flags);
            if (target == null) return false;
            // tML tracks and removes this mod's hooks on unload.
            MonoModHooks.Modify(target, label ? TranslateNameRead : TranslateLiterals);
            return true;
        }
        catch (Exception ex)
        {
            owner.Logger.Warn($"Skipping localization in {type}.{name} ({ex.GetType().Name})");
            return false;
        }
    }

    private static void TranslateLiterals(ILContext il)
    {
        var cursor = new ILCursor(il);
        while (cursor.TryGotoNext(MoveType.After, ins =>
            ins.OpCode == OpCodes.Ldstr && ins.Operand is string text && Words.ContainsKey(text)))
            cursor.EmitDelegate<Func<string, string>>(Translate);
    }

    private static void TranslateNameRead(ILContext il)
    {
        var cursor = new ILCursor(il);
        // Earlier reads compare the English ID with both portrait IDs.
        // Match only the text widget's read, before its null coalescing check.
        if (!cursor.TryGotoNext(MoveType.After,
                ins => ins.OpCode == OpCodes.Ldfld && ins.Operand is FieldReference widget &&
                    widget.DeclaringType.FullName == "StarsAbove.UI.VN.VN" && widget.Name == "speakerName",
                ins => ins.MatchLdloc(out _),
                ins => ins.OpCode == OpCodes.Ldfld && ins.Operand is FieldReference field &&
                    field.DeclaringType.FullName == "StarsAbove.StarsAbovePlayer" &&
                    field.Name == "VNDialogueVisibleName"))
            throw new InvalidOperationException("Speaker label not found.");
        cursor.EmitDelegate<Func<string, string>>(Speaker);
    }
}

