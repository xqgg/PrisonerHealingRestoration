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
            // 内层调用护栏：fake call 期间不再拦截，直接放行执行原版公式
            if (IsProcessingFakeCall)
            {
                return true;
            }

            // 过滤网：自己人回血、或者【优先友军】友军有红字伤兵，原地放行
            if (!isPrisoners || party == null || party.PrisonRoster == null || party.MemberRoster.TotalWounded > 0)
            {
                return true;
            }

            if (party.IsMobile)
            {
                if (party.MobileParty != null)
                {
                    var mobileParty = party.MobileParty;

                    // 只有当它是正式的领主家族主力（IsLordParty）或者是正规常备城守驻军（IsGarrison）时，才允许执行魔改放分！
                    // 排除村民（IsVillager）、强盗（IsBandit）、商队（IsCaravan）、民兵（IsMilitia）、巡逻队（IsPatrolParty）、魔改野怪（IsCustomParty）
                    if (!mobileParty.IsLordParty && !mobileParty.IsGarrison)
                    {
                        return true; // 杂牌军直接原地放行，走原版 1f 低保
                    }

                    // 饥饿：与原版普通兵一致，饥饿时不治疗
                    if (party.IsStarving || (mobileParty.IsGarrison && mobileParty.CurrentSettlement?.IsStarving == true))
                    {
                        __result = new ExplainedNumber(0f, includeDescriptions, null);
                        return false;
                    }
                }

                try
                {
                    IsProcessingFakeCall = true;

                    // 再次走已打补丁的虚方法入口（isPrisoners 传 false），内层 Prefix 会因 IsProcessingFakeCall 放行，
                    // 从而执行原版普通兵治疗公式；外层结果直接返回
                    __result = ((PartyHealingModel)__instance).GetDailyHealingForRegulars(party, false, includeDescriptions);

                    return false; // 拦截原版
                }
                finally
                {
                    IsProcessingFakeCall = false; // 解除状态锁
                }
            }
            else if (party.Settlement?.Town != null)
            {
                // ======================================================================
                // 【分流通道 2：城堡/城镇静态定居点（地牢俘虏营）】
                // ======================================================================
                var town = party.Settlement.Town;
                var settlement = party.Settlement;
                Hero governor = town.Governor;

                // 防御保底：如果城里还没任命总督，地牢走原版 1f 低保
                if (governor == null) return true;

                // 饥饿：与原版驻军一致，饥饿时不治疗
                if (settlement.IsStarving)
                {
                    __result = new ExplainedNumber(0f, includeDescriptions, null);
                    return false;
                }

                ExplainedNumber result = new ExplainedNumber(0f, includeDescriptions, null);

                // 完美复刻原厂的基础回血分：+5点
                result.Add(5f, null, null);

                //只有大城镇（IsTown）才去读取总督的医术分；城堡（Castle）和原厂对齐
                if (settlement.IsTown)
                {
                    SkillHelper.AddSkillBonusForTown(DefaultSkillEffects.GovernorHealingRateBonus, town, ref result);
                }

                // 复刻原版的城堡留宿设施加成（IsFortification 判定）
                // 围城 / 被围 / 被劫掠 / 被洗劫期间不再提供休养加成
                if (settlement.IsFortification
                    && party.SiegeEvent == null
                    && !settlement.IsUnderSiege
                    && !settlement.IsRaided
                    && !settlement.IsUnderRaid)
                {
                    result.Add(10f, new TextObject("{=M0Gpl0dH}In Settlement"));
                }
                __result = result;
                return false;
            }

            return true;
        }
    }
}
