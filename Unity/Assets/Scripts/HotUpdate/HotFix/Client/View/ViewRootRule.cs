/****************************************

* 作者： 闪电黑客
* 日期： 2026/12/10

* 描述： 视图根打开时挂上界面总层。

*/

namespace WorldTree
{
	/// <summary>
	/// 视图根打开时挂上界面总层。
	/// </summary>
	[NodeRuleTarget(nameof(ViewRoot))]
	public static partial class ViewRootOpenRule
	{
		/// <summary>
		/// 打开界面总层。同一类型再打开一次，用根上已经有的那份。
		/// </summary>
		[NodeRule(nameof(Open))]
		private static void OnOpenRule(this ViewRoot self)
		{
			self.AddLayer<FormLayer>().Coroutine();
		}
	}
}
