using UnityEngine;

namespace WorldTree
{
	/// <summary>
	/// 收集器这一级的绘制壳。拿着物体上的 CoatCollector，只认这个物体自己，不往子级找。
	/// 收集器里找到的路径留空；加载池借出的由池写上路径。
	/// </summary>
	public class DrawCollector : ViewDraw<CoatCollector>
	{
		/// <summary>
		/// 收集器所在的物体。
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
}
