using HarmonyLib;
using Helpers;
using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Localization;

namespace PrisonerHealingRestoration
{
    public class PatchPrisonerHealingRestoration
    {
        [ThreadStatic]
        public static bool IsProcessingFakeCall = false;

        // ======================================================================
        // 前置拦截器（Prefix）
        // ======================================================================
        public static bool Prefix(object __instance,
            [HarmonyArgument(0)] PartyBase party,
            [HarmonyArgument(1)] bool isPrisoners,
            [HarmonyArgument(2)] bool includeDescriptions,
            ref ExplainedNumber __result)
        {
            // 作用范围：默认只对玩家家族的部队/定居点生效，可在 MCM 中关闭
            if (Settings.Instance?.OnlyAffectPlayerClan == true && party?.Owner?.Clan != Clan.PlayerClan)
            {
                return true;
            }

            // 内层调用护栏：fake call 期间不再拦截，直接执行原版公式
            if (IsProcessingFakeCall)
            {
                return true;
            }

            // 放行条件：非俘虏治疗、party 为空、监狱里没有受伤的普通俘虏，或队伍里仍有受伤的自己人
            if (!isPrisoners
                || party == null
                || party.PrisonRoster == null
                || party.PrisonRoster.TotalWoundedRegulars == 0
                || party.MemberRoster.TotalWounded > 0)
            {
                return true;
            }

            // 仅处理领主队伍、驻军，以及已任命总督的定居点（城镇/城堡），其余走原版逻辑（原版俘虏治疗固定 +1）
            if (!IsSupportedParty(party))
            {
                return true;
            }

            if (party.IsMobile)
            {
                var mobileParty = party.MobileParty;

                // 饥饿：与原版普通兵一致，饥饿时不治疗
                if (party.IsStarving || (mobileParty.IsGarrison && mobileParty.CurrentSettlement?.IsStarving == true))
                {
                    __result = new ExplainedNumber(0f, includeDescriptions, null);
                    return false;
                }

                try
                {
                    IsProcessingFakeCall = true;

                    // 再次调用虚方法（isPrisoners 传 false），内层 Prefix 因 IsProcessingFakeCall 放行，
                    // 从而执行原版普通兵治疗公式；结果直接返回给外层
                    __result = ((PartyHealingModel)__instance).GetDailyHealingForRegulars(party, false, includeDescriptions);

                    return false; // 拦截原版
                }
                finally
                {
                    IsProcessingFakeCall = false; // 解除状态锁
                }
            }
            else
            {
                // 定居点（城镇/城堡）地牢
                var settlement = party.Settlement;
                var town = settlement.Town;

                // 饥饿：与原版驻军一致，饥饿时不治疗
                if (settlement.IsStarving)
                {
                    __result = new ExplainedNumber(0f, includeDescriptions, null);
                    return false;
                }

                ExplainedNumber result = new ExplainedNumber(0f, includeDescriptions, null);

                // 基础治疗：与原版一致，+5
                result.Add(5f, null, null);

                // 仅城镇计入总督的医术加成，城堡与原版一致
                if (settlement.IsTown)
                {
                    SkillHelper.AddSkillBonusForTown(DefaultSkillEffects.GovernorHealingRateBonus, town, ref result);
                }

                // 定居点加成 +10，与原版一致（围城期间同样生效）
                if (settlement.IsFortification)
                {
                    result.Add(10f, new TextObject("{=M0Gpl0dH}In Settlement"));
                }
                __result = result;
                return false;
            }
        }

        // 支持的范围：领主队伍、驻军，以及已任命总督的定居点（城镇/城堡）
        internal static bool IsSupportedParty(PartyBase party)
        {
            if (party == null)
            {
                return false;
            }
            if (party.IsMobile)
            {
                return party.MobileParty != null && (party.MobileParty.IsLordParty || party.MobileParty.IsGarrison);
            }
            return party.Settlement?.Town?.Governor != null;
        }
    }
}
