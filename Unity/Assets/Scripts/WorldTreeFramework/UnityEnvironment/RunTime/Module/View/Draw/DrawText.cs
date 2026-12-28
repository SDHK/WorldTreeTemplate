using UnityEngine;
using UnityEngine.UI;

namespace WorldTree
{
	/// <summary>
	/// 文本这一级的绘制壳。拿着物体上的 Text，不进加载池，也不销毁窗口上的物体。
	/// </summary>
	public class DrawText : ViewDraw<Text>, IViewText
	{
		class ViewDrawOpen : ViewDrawOpenTag<ViewText, DrawText> { }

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
		/// 文本。直接读写物体上的 Text。
		/// </summary>
		public string Text
		{
			get => Coat != null ? Coat.text : null;
			set { if (Coat != null) Coat.text = value; }
		}
	}
}
