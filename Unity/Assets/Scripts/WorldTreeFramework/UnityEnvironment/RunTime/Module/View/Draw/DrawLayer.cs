using UnityEngine;

namespace WorldTree
{
	/// <summary>
	/// 层这一级的绘制壳。拿着物体上的 CoatLayer，不往子级找，也不进加载池。
	/// </summary>
	public class DrawLayer : ViewDraw<CoatLayer>
	{
		/// <summary>
		/// 是否激活显示
		/// </summary>
		public override bool IsActive => Coat != null && Coat.gameObject.activeSelf;

		/// <summary>
		/// 设置激活显示
		/// </summary>
		public override void SetActive(bool value)
		{
			if (Coat == null) return;
			Coat.gameObject.SetActive(value);
		}
	}

	/// <summary>
	/// 层打开壳。收集器里必须挂着 CoatLayer，层号要和节点一致。
	/// </summary>
	class DrawLayerOpen : ViewDrawOpenRule<ViewLayer>
	{
		/// <inheritdoc/>
		protected override async TreeTask Execute(ViewLayer self)
		{
			await self.TreeTaskCompleted();
			DrawLayer draw = await ViewDrawGetRule.GetDraw<DrawLayer>(self);
			self.Draw = draw;
			draw.Coat.Layer = self.Layer;
		}
	}
}
