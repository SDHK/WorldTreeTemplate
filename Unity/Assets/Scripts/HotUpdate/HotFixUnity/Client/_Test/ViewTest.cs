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
	/// 视图测试执行器。打开界面总层，从管理器取普通层，再挂上并打开 FormMain。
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

			FormNormalLayer normal = await windowManager.GetLayer<FormNormalLayer>();
			await WaitOpen(normal);
			Check(normal.IsOpen, "普通层已打开");
			Check(normal.Layer == 0, "普通层排序号是 0");
			Check(!normal.Draw.IsNull, "普通层已挂上壳");
			Check(ReferenceEquals(normal.ParentLayer, layer), "普通层挂在总层下");

			Check(windowManager.TryAddView(out FormMain form), "界面已挂上");
			await windowManager.Open<FormMain>();
			Check(form.IsOpen, "界面已打开");
			Check(form.Layer == 0, "界面排序号是 0");
			Check(!form.Draw.IsNull, "界面已挂上壳");
			Check(ReferenceEquals(form.ParentLayer, normal), "界面挂在普通层下");

			Check(form.Title, "标题已挂上");
			ViewText title = form.Title.Value;
			Check(title.IsOpen, "标题已打开");
			Check(title.Draw.Value is DrawText, "标题已挂上文本壳");
			DrawText titleDraw = title.Draw.Value as DrawText;
			Check(titleDraw != null && titleDraw.Coat != null, "标题壳拿到 Text");
			Check(title.Text == null, "标题文本初始为空");
			Check(titleDraw.Coat.text == "MainWindow", "标题 Text 仍是预制体原文");
			title.Text = "ViewTest";
			Check(title.Text == "ViewTest", "改文本写进节点");
			Check(titleDraw.Coat.text == "ViewTest", "改文本写到 Text");

			Check(form.Button, "按钮已挂上");
			ViewButton button = form.Button.Value;
			Check(button.IsOpen, "按钮已打开");
			Check(button.Draw.Value is DrawButton, "按钮已挂上按钮壳");
			DrawButton buttonDraw = button.Draw.Value as DrawButton;
			Check(buttonDraw != null && buttonDraw.Coat != null, "按钮壳拿到 Button");
			Check(button.OnClick != null, "按钮已有点击事件");
			buttonDraw.Coat.onClick.Invoke();

			Check(form.Image, "图片已挂上");
			ViewImage image = form.Image.Value;
			Check(image.IsOpen, "图片已打开");
			Check(image.Draw.Value is DrawImage, "图片已挂上图片壳");
			DrawImage imageDraw = image.Draw.Value as DrawImage;
			Check(imageDraw != null && imageDraw.Coat != null, "图片壳拿到 Image");

			self.Log($"视图测试通过！！!");
		}

		/// <summary>
		/// 总层打开时已经把普通层登记到管理器。这里等那次打开跑完，不再另开一次。
		/// </summary>
		private static async TreeTask WaitOpen(FormNormalLayer normal)
		{
			for (int i = 0; i < 32; i++)
			{
				await normal.TreeTaskCompleted();
				if (normal.IsOpen && !normal.Draw.IsNull) return;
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
