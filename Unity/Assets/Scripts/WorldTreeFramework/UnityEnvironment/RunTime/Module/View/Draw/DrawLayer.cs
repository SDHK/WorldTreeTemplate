using UnityEngine;

namespace WorldTree
{
	/// <summary>
	/// 层这一级的绘制壳。拿着物体上的 CoatLayer，不往子级找，也不进加载池。
	/// </summary>
	public class DrawLayer : ViewDraw<CoatLayer>
	{
		/// <summary>
		/// 层所在的物体。
		/// </summary>
		private GameObject Object => Coat != null ? Coat.gameObject : null;

		/// <summary>
		/// 物体的变换。
		/// </summary>
		public Transform Root => Coat != null ? Coat.transform : null;

		/// <summary>
		/// 是否激活显示
		/// </summary>
		public override bool IsActive => Object != null && Object.activeSelf;

		/// <summary>
		/// 设置激活显示
		/// </summary>
		public override void SetActive(bool value)
		{
			if (Object == null) return;
			Object.SetActive(value);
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
			if (draw == null) return;
			if (draw.Coat.Layer != self.Layer)
			{
				byte coatLayer = draw.Coat.Layer;
				draw.Dispose();
				throw new System.Exception($"{self.ViewName} 的 CoatLayer 层号是 {coatLayer}，节点层号是 {self.Layer}");
			}
			self.Draw = draw;
		}
	}
}
