using HarmonyLib;
using System;
using System.IO;
using System.Linq;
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
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    // 部分类型加载失败时，仍处理能拿到的类型
                    types = ex.Types.Where(t => t != null).ToArray();
                    LogException(ex);
                }
                catch (Exception ex)
                {
                    LogException(ex);
                    continue;
                }

                foreach (var type in types)
                {
                    try
                    {
                        // 对所有继承自 PartyHealingModel 的模型类型（不含基类本身）打补丁
                        if (typeof(PartyHealingModel).IsAssignableFrom(type) && type != typeof(PartyHealingModel))
                        {
                            // 取该类重写的 GetDailyHealingForRegulars 方法
                            MethodInfo targetMethod = type.GetMethod("GetDailyHealingForRegulars", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

                            if (targetMethod != null)
                            {
                                // 对所有重写该方法的模型（本体及战帆 DLC 等）挂 Prefix
                                harmony.Patch(targetMethod,
                                    prefix: new HarmonyMethod(typeof(PatchPrisonerHealingRestoration), nameof(PatchPrisonerHealingRestoration.Prefix))
                                );
                            }
                        }

                        // 查找包含 ManageHealingOfPrisonerRegulars 的 CampaignBehaviorBase 子类
                        if (typeof(CampaignBehaviorBase).IsAssignableFrom(type))
                        {
                            MethodInfo behaviorMethod = type.GetMethod("ManageHealingOfPrisonerRegulars", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                            if (behaviorMethod != null)
                            {
                                // 同时挂 Prefix 与 Postfix
                                harmony.Patch(behaviorMethod,
                                    prefix: new HarmonyMethod(typeof(PatchPrisonerHealingXpBehavior), nameof(PatchPrisonerHealingXpBehavior.Prefix)),
                                    postfix: new HarmonyMethod(typeof(PatchPrisonerHealingXpBehavior), nameof(PatchPrisonerHealingXpBehavior.Postfix))
                                );
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        // 单个类型打补丁失败不影响其他类型，异常写入日志
                        LogException(ex);
                    }
                }
            }
        }

        private static void LogException(Exception ex)
        {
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
