using UnityEngine;

namespace WorldTree
{
	/// <summary>
	/// 按视图取绘制壳。T 是要取出的壳类型。名字用视图上的 ViewName，空则用类名。
	/// 没有视图父级才去场景里找收集器。
	/// 父级有 CoatCollector：按名称取，没有就失败。
	/// 父级没有 CoatCollector：按名称从加载池借，挂到父级壳下面。
	/// </summary>
	public static class ViewDrawGetRule
	{
		/// <summary>
		/// 按视图取指定类型的壳。
		/// </summary>
		public static async TreeTask<T> GetDraw<T>(View self)
			where T : ViewDraw
		{
			await self.TreeTaskCompleted();

			if (self.Parent is not View parent)
				return await SceneRoot<T>(self);

			if (!TryCollectorOf(self, parent, out CoatCollector collector))
				return await Load<T>(self, parent);

			string name = NameOf(self);
			if (!collector.TryGet(name, out Object target))
				throw new System.Exception($"{collector.name} 没有挂载 {name}");

			return await BindFound<T>(self, collector, target, name);
		}

		/// <summary>
		/// 父级没有收集器：按名称从加载池借，挂到父级壳下面。
		/// </summary>
		private static async TreeTask<T> Load<T>(View self, View parent)
			where T : ViewDraw
		{
			T loaded = await self.World.PoolGetLoad<T>(NameOf(self));
			if (!await Alive(self))
			{
				loaded?.Dispose();
				return null;
			}

			if (loaded == null) return null;
			Transform root = RootOf(loaded);
			if (root == null) return loaded;
			Transform parentRoot = ParentRoot(parent);
			if (parentRoot != null) root.SetParent(parentRoot, false);
			root.gameObject.SetActive(true);
			return loaded;
		}

		/// <summary>
		/// 把收集器里的目标收成壳。目标是空的，或上面没有这只壳要的组件，都失败。
		/// </summary>
		private static async TreeTask<T> BindFound<T>(View self, CoatCollector collector, Object target, string label)
			where T : ViewDraw
		{
			await self.TreeTaskCompleted();
			if (target == null)
				throw new System.Exception($"{collector.name} 的收集器有 {label}，但目标是空的");
			if (!await Alive(self)) return null;

			self.World.NewUnit(out T draw);
			if (!PutCoat(draw, target))
			{
				draw.Dispose();
				throw new System.Exception($"{collector.name} 的 {label} 上没有 {CoatName(draw)}");
			}
			return draw;
		}

		/// <summary>
		/// 没有视图父级：包住场景里唯一的收集器。
		/// </summary>
		private static async TreeTask<T> SceneRoot<T>(View self)
			where T : ViewDraw
		{
			CoatCollector scene = FindSceneCollector();
			if (!await Alive(self)) return null;

			GameObject.DontDestroyOnLoad(scene.gameObject);
			self.World.NewUnit(out T draw);
			if (!PutCoat(draw, scene))
			{
				draw.Dispose();
				throw new System.Exception("这只壳不拿 CoatCollector");
			}
			return draw;
		}

		/// <summary>
		/// 父级壳所在物体上的收集器。没有壳就失败。物体上没有收集器则返回 false，交给加载。
		/// </summary>
		private static bool TryCollectorOf(View self, View parent, out CoatCollector collector)
		{
			collector = null;
			if (parent.Draw.Value is not ViewDraw draw)
				throw new System.Exception($"{NameOf(self)} 的父级还没有壳");
			if (draw.Target is CoatCollector coat)
			{
				collector = coat;
				return true;
			}

			GameObject body = draw.Target as GameObject;
			if (body == null && draw.Target is Component component) body = component.gameObject;
			if (body == null) return false;
			collector = body.GetComponent<CoatCollector>();
			return collector != null;
		}

		/// <summary>
		/// 父级壳这一级物体的变换。没有就不改父级。
		/// </summary>
		private static Transform ParentRoot(View parent)
		{
			if (parent.Draw.Value is not ViewDraw draw) return null;
			return RootOf(draw);
		}

		/// <summary>
		/// 写入壳上的 Coat。已经是目标组件就直接用，否则取它所在物体上的那个组件。
		/// </summary>
		private static bool PutCoat(ViewDraw draw, Object raw)
		{
			if (draw is ViewDraw<CoatCollector> collectorShell) return PutComponent(collectorShell, raw);
			if (draw is ViewDraw<CoatLayer> layerShell) return PutComponent(layerShell, raw);
			return false;
		}

		/// <summary>
		/// 把平台对象收成壳要的组件。
		/// </summary>
		private static bool PutComponent<T>(ViewDraw<T> shell, Object raw)
			where T : Component
		{
			T coat = raw as T;
			if (coat == null)
			{
				GameObject body = raw as GameObject;
				if (body == null && raw is Component component) body = component.gameObject;
				if (body != null) coat = body.GetComponent<T>();
			}
			if (coat == null) return false;
			shell.Coat = coat;
			return true;
		}

		/// <summary>
		/// 这只壳要的组件名。
		/// </summary>
		private static string CoatName(ViewDraw draw)
		{
			if (draw is ViewDraw<CoatLayer>) return nameof(CoatLayer);
			return nameof(CoatCollector);
		}

		/// <summary>
		/// 壳上这一级物体的变换。没有就不改父级。
		/// </summary>
		private static Transform RootOf(ViewDraw draw)
		{
			if (draw.Target is GameObject gameObject) return gameObject.transform;
			if (draw.Target is Component component) return component.transform;
			return null;
		}

		/// <summary>
		/// 视图名字。添加时已写成类名，控件可以覆盖。
		/// </summary>
		private static string NameOf(View self)
		{
			if (!string.IsNullOrEmpty(self.ViewName)) return self.ViewName;
			return self.GetType().Name;
		}

		/// <summary>
		/// 场景里唯一的收集器。没有或多于一个都抛出。
		/// </summary>
		private static CoatCollector FindSceneCollector()
		{
			CoatCollector found = null;
			CoatCollector[] collectors = Object.FindObjectsOfType<CoatCollector>(true);
			foreach (CoatCollector collector in collectors)
			{
				if (found != null) throw new System.Exception("场景里只能有一个 CoatCollector");
				found = collector;
			}

			if (found == null) throw new System.Exception("场景里没有 CoatCollector");
			return found;
		}

		/// <summary>
		/// 这次打开还有效。
		/// </summary>
		private static async TreeTask<bool> Alive(View self)
		{
			await self.TreeTaskCompleted();
			if (self.IsDisposed) return false;
			TreeTaskToken token = await self.TreeTaskTokenCatch();
			if (self.IsDisposed) return false;
			return token == null || (!token.IsDisposed && token.State != TokenState.Cancel);
		}

	}
}
