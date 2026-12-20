using HarmonyLib;
using System;
using System.IO;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.MountAndBlade;

namespace PrisonerHealingRestoration
{
    public class SubModule : MBSubModuleBase
    {
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();

            var harmony = new Harmony("com.zhangsan.prisonerhealingrestoration");


            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    foreach (var type in assembly.GetTypes())
                    {
                        // 只要这个类继承自医疗基类（PartyHealingModel），且它不是基类本身
                        if (typeof(PartyHealingModel).IsAssignableFrom(type) && type != typeof(PartyHealingModel))
                        {
                            // 抓住它内部重写的 GetDailyHealingForRegulars 方法
                            MethodInfo targetMethod = type.GetMethod("GetDailyHealingForRegulars", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

                            if (targetMethod != null)
                            {
                                // 管你是原版本体还是航海DLC，只要重写了该方法，通通在最外层拍上补丁！
                                harmony.Patch(targetMethod,
                                    prefix: new HarmonyMethod(typeof(PatchPrisonerHealingRestoration), nameof(PatchPrisonerHealingRestoration.Prefix))
                                );
                            }
                        }

                        // 寻找外层消红字的行为类（本体或海洋DLC的Behavior）
                        if (typeof(CampaignBehaviorBase).IsAssignableFrom(type))
                        {
                            MethodInfo behaviorMethod = type.GetMethod("ManageHealingOfPrisonerRegulars", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                            if (behaviorMethod != null)
                            {
                                var prefixMethod = new HarmonyMethod(AccessTools.Method(typeof(PatchPrisonerHealingXpBehavior), nameof(PatchPrisonerHealingXpBehavior.Prefix)));
                                var postfixMethod = new HarmonyMethod(AccessTools.Method(typeof(PatchPrisonerHealingXpBehavior), nameof(PatchPrisonerHealingXpBehavior.Postfix)));

                                // 强行在最外层缝合
                                harmony.Patch(behaviorMethod, prefix: prefixMethod, postfix: postfixMethod);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // 防崩溃保护，但把异常写进日志，避免静默失败
                    try
                    {
                        File.AppendAllText(Path.Combine(Path.GetTempPath(), "PrisonerHealingRestoration.log"),
                            $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}{Environment.NewLine}");
                    }
                    catch
                    {
                    }
                }
            }
        }
    }
}
