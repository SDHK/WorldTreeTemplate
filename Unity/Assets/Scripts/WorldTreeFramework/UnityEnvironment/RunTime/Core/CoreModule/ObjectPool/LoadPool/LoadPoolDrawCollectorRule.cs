using UnityEngine;

namespace WorldTree
{
	/// <summary>
	/// DrawCollector 加载池：预制体放在 CopyObject 上，新建时实例化。还池时移出父级并关掉。
	/// </summary>
	class LoadPoolDrawCollectorRule : AddRule<LoadPool<DrawCollector>>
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
		/// 按 CopyObject 上的预制体实例化并包成壳。挂到谁下面由打开时决定。
		/// </summary>
		private static async TreeTask<ILoadUnit> New(LoadPool pool)
		{
			GameObject prefab = await LoadPrefab(pool);
			GameObject instance = UnityEngine.Object.Instantiate(prefab);
			instance.name = pool.LoadPath;
			instance.SetActive(false);
			CoatCollector coat = instance.GetComponent<CoatCollector>();
			if (coat == null)
			{
				UnityEngine.Object.Destroy(instance);
				throw new System.Exception($"视图预制体上没有 CoatCollector：{pool.LoadPath}");
			}
			return new DrawCollector { Coat = coat };
		}

		/// <summary>
		/// 预制体只加载一次，留在 CopyObject 上。资源句柄由资源管理器按地址留着。
		/// </summary>
		private static async TreeTask<GameObject> LoadPrefab(LoadPool pool)
		{
			if (pool.CopyObject is GameObject ready)
			{
				await pool.TreeTaskCompleted();
				return ready;
			}
			GameObject prefab = await pool.World.GetAssetManager().LoadAssetAsync<GameObject>(pool.LoadPath);
			if (prefab == null) throw new System.Exception($"找不到视图预制体：{pool.LoadPath}");
			pool.CopyObject = prefab;
			return prefab;
		}

		/// <summary>
		/// 移出父级并关掉，物体留在壳上供下次借出。
		/// </summary>
		private static void Recycle(LoadPool pool, ILoadUnit obj)
		{
			if (obj is not DrawCollector draw || draw.Coat == null) return;
			GameObject body = draw.Coat.gameObject;
			body.transform.SetParent(null, false);
			body.SetActive(false);
		}

		/// <summary>
		/// 池丢掉这份实例时拆掉物体。CopyObject 上的预制体留着。
		/// </summary>
		private static void Destroy(LoadPool pool, ILoadUnit obj)
		{
			if (obj is not DrawCollector draw || draw.Coat == null) return;
			UnityEngine.Object.Destroy(draw.Coat.gameObject);
			draw.Target = null;
		}
	}
}
