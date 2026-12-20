using HarmonyLib;
using Helpers;
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Localization;

namespace PrisonerHealingRestoration
{
    public class PatchPrisonerHealingRestoration
    {
        public static bool IsProcessingFakeCall = false;

        // 逆向引元空方法（内容由 SubModule 自动灌注原版/DLC 纯净公式）
        public static ExplainedNumber CallOriginalDailyHealing(object instance, PartyBase party, bool isPrisoners, bool includeDescriptions)
        {
            throw new NotImplementedException("Harmony will dynamically replace it at runtime.");
        }

        // ======================================================================
        // 1. 前置拦截器（Prefix） —— 实体指针 + 物理级智能分流经验发放
        // ======================================================================
        // 注意：Prefix 注入原方法参数必须用 [HarmonyArgument(index)] 按位置绑定。
        // 按名字绑定会因各模型参数名不同而失败（本体是 party/isPrisoners，战帆 DLC 是 partyBase/isPrisoner）。
        public static bool Prefix(object __instance,
            [HarmonyArgument(0)] PartyBase party,
            [HarmonyArgument(1)] bool isPrisoners,
            [HarmonyArgument(2)] bool includeDescriptions,
            ref ExplainedNumber __result)
        {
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
                }

                try
                {
                    IsProcessingFakeCall = true;

                    // 核心自适应调用纯净公式（指标直接喂给外层，外层会自动去消红字）
                    __result = CallOriginalDailyHealing(__instance, party, false, includeDescriptions);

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

                ExplainedNumber result = new ExplainedNumber(0f, includeDescriptions, null);

                // 完美复刻原厂的基础回血分：+5点
                result.Add(5f, null, null);

                //只有大城镇（IsTown）才去读取总督的医术分；城堡（Castle）和原厂对齐
                if (settlement.IsTown)
                {
                    SkillHelper.AddSkillBonusForTown(DefaultSkillEffects.GovernorHealingRateBonus, town, ref result);
                }

                // 复刻原厂的城堡留宿设施加成（IsFortification 判定）
                if (party.Settlement.IsFortification)
                {
                    result.Add(10f, new TextObject("{=M0Gpl0dH}In Settlement"));
                }
                __result = result;
                return false;
            }

            return true;
        }

        // ======================================================================
        // 2. 字节码修改器（Transpiler）俘虏回血公式的【饥饿状态】和【士气状态】的过滤器
        // ======================================================================
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);

            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].opcode == OpCodes.Callvirt && codes[i].operand?.ToString().Contains("get_IsStarving") == true)
                {
                    codes.Insert(i + 1, new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(PatchPrisonerHealingRestoration), nameof(FilterStarvingState))));
                    i++;
                }

                if (codes[i].opcode == OpCodes.Callvirt && codes[i].operand?.ToString().Contains("get_Morale") == true)
                {
                    codes.Insert(i + 1, new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(PatchPrisonerHealingRestoration), nameof(FilterMoraleState))));
                    i++;
                }
            }

            return codes;
        }

        public static bool FilterStarvingState(bool originalIsStarving)
        {
            if (IsProcessingFakeCall) return false;
            return originalIsStarving;
        }

        public static float FilterMoraleState(float originalMorale)
        {
            if (IsProcessingFakeCall) return 0f;
            return originalMorale;
        }
    }
}
