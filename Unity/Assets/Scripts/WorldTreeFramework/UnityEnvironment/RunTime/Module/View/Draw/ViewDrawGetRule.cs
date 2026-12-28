using UnityEngine;

namespace WorldTree
{
	/// <summary>
	/// 按视图取绘制壳。T 是要取出的壳类型。名字用视图上的 ViewName，空则用类名。
	/// 没有视图父级才去场景里找收集器。
	/// 父级有 CoatCollector：按名称取，没有就失败。
	/// 父级没有 CoatCollector：只有 DrawCollector 才按名称从加载池借，挂到父级壳下面。
	/// 层和控件不向池借。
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
			{
				if (typeof(T) != typeof(DrawCollector))
					throw new System.Exception($"{self.ViewName} 的父级没有收集器");
				return await Load<T>(self, parent);
			}

			string name = self.ViewName;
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
			T loaded = await self.World.PoolGetLoad<T>(self.ViewName);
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
		/// 把收集器里的目标收成壳。目标是空的就失败。收集器已经按行写入对应组件，这里直接交给壳。
		/// </summary>
		private static async TreeTask<T> BindFound<T>(View self, CoatCollector collector, Object target, string label)
			where T : ViewDraw
		{
			await self.TreeTaskCompleted();
			if (target == null)
				throw new System.Exception($"{collector.name} 的收集器有 {label}，但目标是空的");
			if (!await Alive(self)) return null;

			self.World.NewUnit(out T draw);
			draw.Target = target;
			return draw;
		}

		/// <summary>
		/// 没有视图父级：按 ViewName 包住场景里的收集器。
		/// </summary>
		private static async TreeTask<T> SceneRoot<T>(View self)
			where T : ViewDraw
		{
			CoatCollector scene = FindSceneCollector(self.ViewName);
			if (!await Alive(self)) return null;

			GameObject.DontDestroyOnLoad(scene.gameObject);
			self.World.NewUnit(out T draw);
			draw.Target = scene;
			return draw;
		}

		/// <summary>
		/// 父级壳所在物体上的收集器。没有壳就失败。物体上没有收集器则返回 false，交给加载。
		/// </summary>
		private static bool TryCollectorOf(View self, View parent, out CoatCollector collector)
		{
			collector = null;
			if (parent.Draw.Value is not ViewDraw draw)
				throw new System.Exception($"{self.ViewName} 的父级还没有壳");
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
		/// 壳上这一级物体的变换。没有就不改父级。
		/// </summary>
		private static Transform RootOf(ViewDraw draw)
		{
			if (draw.Target is GameObject gameObject) return gameObject.transform;
			if (draw.Target is Component component) return component.transform;
			return null;
		}

		/// <summary>
		/// 按 ViewName 取场景里的收集器。物体短名对上即可。没有或多只都抛出。
		/// </summary>
		private static CoatCollector FindSceneCollector(string name)
		{
			CoatCollector found = null;
			CoatCollector[] collectors = Object.FindObjectsOfType<CoatCollector>(true);
			foreach (CoatCollector collector in collectors)
			{
				if (collector.gameObject.name != name) continue;
				if (found != null) throw new System.Exception($"场景里有多只名为 {name} 的 CoatCollector");
				found = collector;
			}

			if (found == null) throw new System.Exception($"场景里没有名为 {name} 的 CoatCollector");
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
