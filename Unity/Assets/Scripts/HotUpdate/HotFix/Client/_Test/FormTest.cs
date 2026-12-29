/****************************************

* 作者： 闪电黑客
* 日期： 2025/10/16

* 描述： 测试窗口与绑定。

*/

namespace WorldTree
{

	/// <summary>
	/// 测试界面
	/// </summary>
	public partial class FormMain : ViewForm
	{
		class RootLayer : RootLayerOfTag<FormMain, FormNormalLayer> { }

		/// <summary>
		/// 名称
		/// </summary>
		public string Name;

		/// <summary>
		/// 测试文本
		/// </summary>
		public NodeRef<ViewText> Title;

		/// <summary>
		/// 测试按钮
		/// </summary>
		public NodeRef<ViewButton> Button;

		/// <summary>
		/// 测试图片
		/// </summary>
		public NodeRef<ViewImage> Image;

	}



	[NodeRuleTarget(nameof(FormMain))]
	public static partial class FormTestRule
	{
		[NodeRule(nameof(Open))]
		private static void OnOpenRule(this FormMain self)
		{
			self.Log($"界面节点添加！！!{self.Depth}:{self.Layer}:{self.Order}");
		}


		/// <summary>
		/// 按钮点击
		/// </summary>
		[EventRule(nameof(self.Button.Value.OnClick))]
		private static void OnButtonClickRule(this FormMain self)
		{
			self.Log("按钮点击！！!");
		}




		[NodeRule(nameof(LayerChange))]
		[RuleSwitch(nameof(OnLayerChangeRule), nameof(self.Id), 10L)]
		private static void OnLayerChangeRule(this FormMain self)
		{

			self.Log($"界面层级变更！！!{self.Depth}:{self.Layer}:{self.Order}");
		}
	}
}
