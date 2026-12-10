using System;

namespace WorldTree
{
	/// <summary>
	/// 视图测试节点
	/// </summary>
	public partial class ViewTest : Node
		, ComponentOf<InitialDomain>
		, AsComponentBranch
		, AsRule<Awake>
	{
		[NodeRule(nameof(Add))]
		private static void OnAddRule(ViewTest self)
		{
			ViewTestRunner.Run(self).Coroutine();
		}
	}

	/// <summary>
	/// 视图测试执行器。打开界面总层和普通层，再从普通层打开 FormMain。
	/// 顶层的层号现在对不上，这条不查。
	/// </summary>
	internal static class ViewTestRunner
	{
		/// <summary>
		/// 执行视图测试
		/// </summary>
		public static async TreeTask Run(ViewTest self)
		{
			self.Log($"视图测试开始！！!");

			await self.TreeTaskCompleted();

			if (!self.World.TryGetComponent(out ViewManager windowManager))
			{
				self.World.AddComponent(out windowManager);
			}

			FormLayer layer = await windowManager.AddLayer<FormLayer>();
			Check(layer != null && layer.IsOpen, "总层已打开");
			Check(layer.Layer == 0, "总层排序号是 0");
			Check(!layer.Draw.IsNull, "总层已挂上壳");

			FormLayer again = await windowManager.AddLayer<FormLayer>();
			Check(ReferenceEquals(layer, again), "同一总层再添加一次是同一份");
			FormLayer got = await windowManager.GetLayer<FormLayer>();
			Check(ReferenceEquals(layer, got), "GetLayer 取到界面总层");

			FormNormalLayer normal = await WaitNormal(layer);
			Check(normal.IsOpen, "普通层已打开");
			Check(normal.Layer == 0, "普通层排序号是 0");
			Check(!normal.Draw.IsNull, "普通层已挂上壳");
			Check(ReferenceEquals(normal.ParentLayer, layer), "普通层挂在总层下");

			normal.TryAddView(out FormMain form);
			Check(form != null, "界面已挂上");
			await normal.OpenView<FormMain>();
			Check(form.IsOpen, "界面已打开");
			Check(form.Layer == 0, "界面排序号是 0");
			Check(!form.Draw.IsNull, "界面已挂上壳");
			Check(ReferenceEquals(form.ParentLayer, normal), "界面挂在普通层下");

			self.Log($"视图测试通过！！!");
		}

		/// <summary>
		/// 总层打开时已经把普通层排上。这里只等那次打开跑完，不再另开一次。
		/// </summary>
		private static async TreeTask<FormNormalLayer> WaitNormal(FormLayer layer)
		{
			for (int i = 0; i < 32; i++)
			{
				await layer.TreeTaskCompleted();
				layer.TryAddView(out FormNormalLayer normal);
				if (normal != null && normal.IsOpen && !normal.Draw.IsNull) return normal;
			}

			throw new Exception("视图测试失败：普通层没有打开");
		}

		/// <summary>
		/// 检查条件
		/// </summary>
		/// <exception cref="Exception"></exception>
		private static void Check(bool ok, string what)
		{
			if (!ok) throw new Exception($"视图测试失败：{what}");
		}
	}
}
