namespace WorldTree
{
	/// <summary>
	/// 视图根打开：没有视图父级，GetDraw 去场景里找收集器并写入 Draw。
	/// </summary>
	class DrawRootOpen : ViewDrawOpenRule<ViewRoot>
	{
		protected override async TreeTask Execute(ViewRoot self)
		{
			await self.TreeTaskCompleted();
			DrawCollector draw = await ViewDrawGetRule.GetDraw<DrawCollector>(self);
			if (draw != null) self.Draw = draw;
		}
	}

	/// <summary>
	/// 视图根关闭：释放壳并清空 Draw，不销毁场景物体。
	/// </summary>
	class DrawRootClose : ViewDrawCloseRule<ViewRoot>
	{
		protected override void Execute(ViewRoot self)
		{
			if (self.Draw.Value is DrawCollector draw)
			{
				self.Draw = null;
				draw.Dispose();
			}
		}
	}
}
