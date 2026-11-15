using UnityEngine;

namespace WorldTree
{
	/// <summary>
	/// 这一级的绘制壳。Body 就是这一级物体。
	/// 收集器里找到的路径留空；加载池借出的由池写上路径。
	/// 物体上可以挂 CoatCollector，只认这个物体自己，不往子级找。
	/// </summary>
	public class DrawCollector : ViewDraw
	{
		/// <summary>
		/// 这一级的物体。
		/// </summary>
		public GameObject Body;

		/// <summary>
		/// 物体的变换。
		/// </summary>
		public Transform Root => Body != null ? Body.transform : null;

		/// <summary>
		/// 是否激活显示
		/// </summary>
		public override bool IsActive => Body != null && Body.activeSelf;

		/// <summary>
		/// 设置激活显示
		/// </summary>
		public override void SetActive(bool value)
		{
			if (Body == null) return;
			Body.SetActive(value);
		}

		/// <summary>
		/// 路径为空只丢掉引用，场景物体留着。有路径则还回加载池，物体留在壳上。
		/// </summary>
		public override void Dispose()
		{
			if (string.IsNullOrEmpty(LoadPath)) Body = null;
			base.Dispose();
		}
	}

	/// <summary>
	/// DrawCollector 加载池：按路径实例化预制体，还池时移出父级并关掉。
	/// </summary>
	class DrawCollectorPoolAdd : AddRule<LoadPool<DrawCollector>>
	{
		/// <summary>
		/// 装上新建、还池和销毁。
		/// </summary>
		protected override void Execute(LoadPool<DrawCollector> self)
		{
			self.NewObject = New;
			self.ObjectOnRecycle = Recycle;
			self.DestroyObject = Destroy;
		}

		/// <summary>
		/// 按路径加载预制体并包成壳。挂到谁下面由打开时决定。
		/// </summary>
		private static async TreeTask<ILoadUnit> New(LoadPool pool)
		{
			GameObject prefab = await pool.World.GetAssetManager().LoadAssetAsync<GameObject>(pool.LoadPath);
			if (prefab == null) throw new System.Exception($"找不到视图预制体：{pool.LoadPath}");

			GameObject instance = UnityEngine.Object.Instantiate(prefab);
			instance.name = pool.LoadPath;
			instance.SetActive(false);
			return new DrawCollector { Body = instance };
		}

		/// <summary>
		/// 移出父级并关掉，物体留在壳上供下次借出。
		/// </summary>
		private static void Recycle(LoadPool pool, ILoadUnit obj)
		{
			if (obj is not DrawCollector draw || draw.Body == null) return;
			draw.Body.transform.SetParent(null, false);
			draw.Body.SetActive(false);
		}

		/// <summary>
		/// 池丢掉这份实例时拆掉物体。
		/// </summary>
		private static void Destroy(LoadPool pool, ILoadUnit obj)
		{
			if (obj is not DrawCollector draw || draw.Body == null) return;
			UnityEngine.Object.Destroy(draw.Body);
			draw.Body = null;
		}
	}

	/// <summary>
	/// 窗口和控件打开壳。
	/// </summary>
	class DrawOpen : ViewDrawOpenRule<View>
	{
		/// <inheritdoc/>
		protected override async TreeTask Execute(View self)
		{
			await self.TreeTaskCompleted();
			if (self is ViewLayer) return;
			DrawCollector draw = await ViewDrawGetRule.GetDraw<DrawCollector>(self);
			if (draw != null) self.Draw = draw;
		}
	}

	/// <summary>
	/// 窗口和控件关闭壳。
	/// </summary>
	class DrawClose : ViewDrawCloseRule<View>
	{
		/// <inheritdoc/>
		protected override void Execute(View self)
		{
			if (self.Draw.Value is not ViewDraw draw) return;
			self.Draw = null;
			draw.Dispose();
		}
	}
}
