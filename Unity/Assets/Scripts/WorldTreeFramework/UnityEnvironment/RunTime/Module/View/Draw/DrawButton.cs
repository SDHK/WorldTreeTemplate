using UnityEngine.Events;
using UnityEngine.UI;

namespace WorldTree
{
	/// <summary>
	/// 按钮这一级的绘制壳。拿着物体上的 Button，不进加载池，也不销毁窗口上的物体。
	/// 打开时把点击接到节点上，释放时拆掉，避免窗口物体上留下旧监听。
	/// </summary>
	public class DrawButton : ViewDraw<Button>, IViewButton
	{
		/// <summary>
		/// 当前这趟对应的按钮节点。
		/// </summary>
		private NodeRef<ViewButton> view;

		/// <summary>
		/// 挂在物体 Button 上的点击回调。拆监听时要用同一份。
		/// </summary>
		private UnityAction clickAction;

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

		/// <summary>
		/// 把点击接到指定按钮节点。先拆掉上一趟的监听。
		/// </summary>
		public void Bind(ViewButton button)
		{
			Unbind();
			view = button;
			if (Coat == null) return;
			clickAction = OnCoatClick;
			Coat.onClick.AddListener(clickAction);
		}

		/// <summary>
		/// 释放时拆掉点击监听，再丢掉物体引用。
		/// </summary>
		public override void Dispose()
		{
			Unbind();
			base.Dispose();
		}

		/// <summary>
		/// 物体上的按钮被点到。节点还在就发出点击。
		/// </summary>
		private void OnCoatClick()
		{
			ViewButton button = view.Value;
			if (button == null || button.IsDisposed) return;
			button.Click();
		}

		/// <summary>
		/// 拆掉物体上的点击监听，并丢掉节点引用。
		/// </summary>
		private void Unbind()
		{
			if (Coat != null && clickAction != null)
				Coat.onClick.RemoveListener(clickAction);
			clickAction = null;
			view = default;
		}
	}

	/// <summary>
	/// 按钮打开壳。挂上壳之后把点击接到节点。
	/// </summary>
	class DrawButtonOpen : ViewDrawOpenRule<ViewButton>
	{
		/// <inheritdoc/>
		protected override async TreeTask Execute(ViewButton self)
		{
			await self.TreeTaskCompleted();
			DrawButton draw = await ViewDrawGetRule.GetDraw<DrawButton>(self);
			if (draw == null) return;
			self.Draw = draw;
			draw.Bind(self);
		}
	}
}
