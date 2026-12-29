/****************************************

* 作者：闪电黑客
* 日期：2025/6/13 14:42

* 描述：

*/
using System;
using System.Collections.Generic;

namespace WorldTree.SourceGenerator
{
	/// <summary>
	/// 生成器设置
	/// </summary>
	public static class ProjectConfigHelper
	{
		public static HashSet<Type> CoreConfigs = new() {
			typeof(BranchSupplementGeneratorRun) ,
			typeof(INodeProxyGeneratorRun),
			typeof(NodeExtensionMethodGeneratorRun),
			typeof(NodeBranchHelperGeneratorRun),
			typeof(RuleClassGeneratorRun),

			typeof(RuleSupplementGeneratorRun),
			typeof(RuleMethodGeneratorRun),
			typeof(EventRuleGeneratorRun),
			typeof(RuleExtensionMethodGeneratorRun),
			typeof(TreeCopyGeneratorRun),
			typeof(TreeDataSerializeGeneratorRun),
			typeof(TreePackSerializeGeneratorRun),
		};
		public static HashSet<Type> UnityCoreConfigs = new() {
			typeof(INodeProxyGeneratorRun),
			typeof(RuleSupplementGeneratorRun),
			typeof(RuleMethodGeneratorRun),
			typeof(EventRuleGeneratorRun),
			typeof(TreeCopyGeneratorRun),
			typeof(TreeDataSerializeGeneratorRun),
			typeof(TreePackSerializeGeneratorRun),
		};
		public static HashSet<Type> ModuleConfigs = new()
		{
			typeof(INodeProxyGeneratorRun),
			typeof(RuleSupplementGeneratorRun),
			typeof(TreeCopyGeneratorRun),
			typeof(TreeDataSerializeGeneratorRun),
			typeof(TreePackSerializeGeneratorRun),
			typeof(RuleMethodGeneratorRun),
			typeof(EventRuleGeneratorRun),
			typeof(ViewFieldOpenGeneratorRun),
		};
	}

	/// <summary>
	/// Unity环境配置
	/// </summary>
	public class ProjectGeneratorSetting : ProjectGeneratorsConfig
	{
		public ProjectGeneratorSetting()
		{
			ArgumentCount = 5;

			Add("WorldTree.Core", ProjectConfigHelper.CoreConfigs);
			Add("WorldTree.CoreUnity", ProjectConfigHelper.UnityCoreConfigs);

			Add("WorldTree.Module", ProjectConfigHelper.ModuleConfigs);
			Add("WorldTree.HotFix", ProjectConfigHelper.ModuleConfigs);
			Add("WorldTree.HotFixUnity", ProjectConfigHelper.ModuleConfigs);
		}
	}
}
