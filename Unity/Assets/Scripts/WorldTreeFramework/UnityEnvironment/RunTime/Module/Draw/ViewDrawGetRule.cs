using UnityEngine;

namespace WorldTree
{
	/// <summary>
	/// 按视图取绘制壳。T 是要取出的壳类型。名字用视图上的 ViewName，空则用类名。
	/// 没有视图父级才去场景里找收集器。有父级就用父级壳上的表，不去场景里找。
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

			if (self.Parent is not View)
				return await SceneRoot<T>(self);

			if (!TryParentBody(self, out GameObject parentBody))
				throw new System.Exception($"{NameOf(self)} 的父级还没有壳");

			string name = NameOf(self);
			CoatCollector collector = parentBody.GetComponent<CoatCollector>();
			if (collector != null && collector.TryGet(name, out Object target))
			{
				GameObject child = ObjectOf(target);
				if (child == null)
					throw new System.Exception($"{collector.name} 的收集器有 {name}，但目标是空的");
				if (!await Alive(self)) return null;

				self.World.NewUnit(out T draw);
				SetBody(draw, child);
				return draw;
			}

			T loaded = await self.World.PoolGetLoad<T>(name);
			if (!await Alive(self))
			{
				loaded?.Dispose();
				return null;
			}

			if (loaded == null) return null;
			Transform root = RootOf(loaded);
			if (root != null)
			{
				root.SetParent(parentBody.transform, false);
				root.gameObject.SetActive(true);
			}
			return loaded;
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
			SetBody(draw, scene.gameObject);
			return draw;
		}

		/// <summary>
		/// 只看直接父级。没有壳就停，不往上找。
		/// </summary>
		private static bool TryParentBody(View self, out GameObject body)
		{
			body = null;
			if (self.Parent is not View parent) return false;
			if (parent.Draw.Value is not ViewDraw draw) return false;
			body = BodyOf(draw);
			return body != null;
		}

		/// <summary>
		/// 把这一级物体交给壳。DrawCollector 写入 Body，其它壳放在 Target。
		/// </summary>
		private static void SetBody(ViewDraw draw, GameObject body)
		{
			if (draw is DrawCollector collector) collector.Body = body;
			draw.Target = body;
		}

		/// <summary>
		/// 壳上这一级物体。
		/// </summary>
		private static GameObject BodyOf(ViewDraw draw)
		{
			if (draw is DrawCollector collector && collector.Body != null) return collector.Body;
			return ObjectOf((GameObject)draw.Target);
		}

		/// <summary>
		/// 壳上这一级物体的变换。没有就不改父级。
		/// </summary>
		private static Transform RootOf(ViewDraw draw)
		{
			GameObject body = BodyOf(draw);
			return body != null ? body.transform : null;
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

		/// <summary>
		/// 收集项就是这一级的物体。组件则取它所在的物体，不再往下找。
		/// </summary>
		private static GameObject ObjectOf(Object target)
		{
			if (target is GameObject gameObject) return gameObject;
			if (target is Component component) return component.gameObject;
			return null;
		}
	}
}
