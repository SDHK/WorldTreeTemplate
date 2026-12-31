using UnityEngine;
using UnityEngine.UI;

namespace WorldTree
{
	/// <summary>
	/// 图片这一级的绘制壳。拿着物体上的 Image，不进加载池，也不销毁窗口上的物体。
	/// 地址赋值就按地址换图。
	/// </summary>
	public class DrawImage : ViewDraw<Image>, IViewImage
	{
		class ViewDrawOpen : ViewDrawOpenTag<ViewImage, DrawImage> { }

		/// <summary>
		/// 换图序号。每次赋值加一，加载回来时序号对不上就丢弃，防过期地址回写。
		/// </summary>
		private int version;

		/// <summary>
		/// 当前地址。
		/// </summary>
		private string url;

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
		/// 图片地址。赋值就按地址换图。
		/// </summary>
		public string Url
		{
			get => url;
			set
			{
				url = value;
				Load(value).Coroutine();
			}
		}

		/// <summary>
		/// 按地址加载精灵并写到物体上。地址为空就清掉图。
		/// </summary>
		private async TreeTask Load(string address)
		{
			int v = ++version;
			await this.TreeTaskCompleted();

			Sprite sprite = null;
			if (!string.IsNullOrEmpty(address))
				sprite = await this.World.GetAssetManager().LoadAssetAsync<Sprite>(address);

			if (v != version || IsDisposed || Coat == null) return;
			Coat.sprite = sprite;
		}

		/// <summary>
		/// 释放时让在途加载失效，并丢掉地址。
		/// </summary>
		public override void Dispose()
		{
			version++;
			url = null;
			base.Dispose();
		}
	}
}
