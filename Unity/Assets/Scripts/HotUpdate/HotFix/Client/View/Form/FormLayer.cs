/****************************************

* 作者： 闪电黑客
* 日期： 2026/12/10

* 描述： 界面总层。

*/

namespace WorldTree
{
	/// <summary>
	/// 界面总层。挂在视图根上，下面放普通层和顶层。
	/// </summary>
	public class FormLayer : ViewRootLayer
	{
	}

	/// <summary>
	/// 界面总层打开时挂上子层。先普通层，再顶层。
	/// </summary>
	[NodeRuleTarget(nameof(FormLayer))]
	public static partial class FormLayerRule
	{
		/// <summary>
		/// 打开普通层和顶层。排序号用这一层打开栈的位置。
		/// </summary>
		[NodeRule(nameof(Open))]
		private static void OnOpenRule(this FormLayer self)
		{
			self.TryAddView(out FormNormalLayer _);
			self.OpenView<FormNormalLayer>().Coroutine();
			self.TryAddView(out FormTopLayer _);
			self.OpenView<FormTopLayer>().Coroutine();
		}
	}
}
