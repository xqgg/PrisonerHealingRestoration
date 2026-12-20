using HarmonyLib;
using PrisonerHealingRestoration;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

public class PatchPrisonerHealingXpBehavior
{


    // 1. 治疗前（Prefix）：记录各兵牌治疗前的伤兵数
    public static void Prefix([HarmonyArgument(0)] PartyBase partyBase, ref Dictionary<CharacterObject, int> __state)
    {
        // 作用范围：与治疗端共用同一个 MCM 开关（默认仅玩家家族）
        if (Settings.Instance?.OnlyAffectPlayerClan == true && partyBase?.Owner?.Clan != Clan.PlayerClan)
        {
            return;
        }

        if (partyBase == null || partyBase.PrisonRoster == null) return;

        if (partyBase.IsMobile && partyBase.MobileParty != null)
        {
            var mobileParty = partyBase.MobileParty;
            if (!mobileParty.IsLordParty && !mobileParty.IsGarrison)
            {
                return;
            }
        }
        else if (partyBase.Settlement?.Town?.Governor == null)
        {
            return;
        }

        __state = new Dictionary<CharacterObject, int>();
        var prisonRoster = partyBase.PrisonRoster;
        for (int i = 0; i < prisonRoster.Count; i++)
        {
            CharacterObject character = prisonRoster.GetCharacterAtIndex(i);
            if (character != null && character.IsRegular)
            {
                __state[character] = prisonRoster.GetElementWoundedNumber(i);
            }
        }
    }

    // 2. 治疗后（Postfix）：按实际治疗数发放经验
    public static void Postfix([HarmonyArgument(0)] PartyBase partyBase, Dictionary<CharacterObject, int> __state)
    {
        if (partyBase == null || partyBase.PrisonRoster == null || __state == null || __state.Count == 0) return;

        if (partyBase.IsMobile && partyBase.MobileParty != null)
        {
            var mobileParty = partyBase.MobileParty;
            if (!mobileParty.IsLordParty && !mobileParty.IsGarrison)
            {
                return;
            }
        }
        else if (partyBase.Settlement?.Town?.Governor == null)
        {
            return;
        }

        var prisonRoster = partyBase.PrisonRoster;
        int totalHealedCount = 0;
        float totalTierScoreSum = 0f;

        // 对比治疗前后的伤兵数，统计实际治疗人数
        foreach (var record in __state)
        {
            CharacterObject character = record.Key;
            int beforeWounded = record.Value;

            int currentIndex = prisonRoster.FindIndexOfTroop(character);
            int afterWounded = (currentIndex >= 0) ? prisonRoster.GetElementWoundedNumber(currentIndex) : 0;

            int elementHealed = beforeWounded - afterWounded;

            if (elementHealed > 0)
            {
                totalHealedCount += elementHealed;
                totalTierScoreSum += character.Tier * elementHealed;
            }
        }

        // 发放经验
        if (totalHealedCount > 0)
        {
            float preciseAverageTier = totalTierScoreSum / totalHealedCount;

            if (partyBase.IsMobile)
            {
                // 移动队伍：按原版规则给随军医生发经验
                SkillLevelingManager.OnRegularTroopHealedWhileWaiting(partyBase.MobileParty, totalHealedCount, preciseAverageTier);
            }
            else if (partyBase.Settlement?.Town?.Governor != null)
            {
                // 定居点：给总督发医术经验（原版城镇经验为两倍）
                Hero governorHero = partyBase.Settlement.Town.Governor;
                float rawXp = 5f * totalHealedCount * preciseAverageTier;
                if (partyBase.Settlement.IsTown) rawXp *= 2f;

                int totalXpGained = (int)rawXp;
                if (totalXpGained > 0)
                {
                    governorHero.AddSkillXp(DefaultSkills.Medicine, totalXpGained);
                }
            }
        }
    }
}