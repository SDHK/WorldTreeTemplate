namespace WorldTree
{
	/// <summary>
	/// 打开时取指定壳并写入 Draw。没有额外绑定逻辑时直接继承这个。
	/// 有校验或同步的，继续写 <see cref="ViewDrawOpenRule{N}"/>。
	/// </summary>
	public abstract class ViewDrawOpenTag<V, TDraw> : ViewDrawOpenRule<V>
		where V : View
		where TDraw : ViewDraw
	{
		/// <inheritdoc/>
		protected override async TreeTask Execute(V self)
		{
			await self.TreeTaskCompleted();
			TDraw draw = await ViewDrawGetRule.GetDraw<TDraw>(self);
			if (draw != null) self.Draw = draw;
		}
	}

	/// <summary>
	/// 窗口打开壳。没有专用壳的控件也会落到这里。
	/// </summary>
	class DrawOpen : ViewDrawOpenTag<View, DrawCollector>
	{
	}

	/// <summary>
	/// 窗口和控件关闭壳。路径为空的壳只丢掉引用，不拆物体。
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
