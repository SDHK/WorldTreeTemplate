namespace WorldTree
{
	/// <summary>
	/// 窗口和控件打开壳。
	/// </summary>
	class DrawOpen : ViewDrawOpenRule<View>
	{
		/// <inheritdoc/>
		protected override async TreeTask Execute(View self)
		{
			await self.TreeTaskCompleted();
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
