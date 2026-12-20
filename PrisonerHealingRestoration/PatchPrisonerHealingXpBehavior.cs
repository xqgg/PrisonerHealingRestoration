using HarmonyLib;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

public class PatchPrisonerHealingXpBehavior
{


    // 1. 进门前（Prefix）：趁着原版还没消红字，死死记下每个兵牌的初始伤兵数
    public static void Prefix([HarmonyArgument(0)] PartyBase partyBase, ref Dictionary<CharacterObject, int> __state)
    {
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

    // 2. 出门后（Postfix）：💥【此时原版大循环已经100%全部执行完，红字已经彻底变白！】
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

        // 对账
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

        // 结算发经验
        if (totalHealedCount > 0)
        {
            float preciseAverageTier = totalTierScoreSum / totalHealedCount;

            if (partyBase.IsMobile)
            {
                // 野战赶路：给随军医生发经验
                SkillLevelingManager.OnRegularTroopHealedWhileWaiting(partyBase.MobileParty, totalHealedCount, preciseAverageTier);
            }
            else if (partyBase.Settlement?.Town?.Governor != null)
            {
                // 城镇地下城：给总督发经验，复刻原厂2倍城镇加成红利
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