using UnityEngine;

namespace WorldTree
{
	/// <summary>
	/// 层外套：挂在每个 ViewLayer 物体上，记下层号和自己的 Canvas。
	/// </summary>
	[DisallowMultipleComponent]
	public class CoatLayer : MonoBehaviour
	{
		/// <summary>
		/// 层号
		/// </summary>
		[Range(0, 7)]
		[SerializeField]
		private byte layer;

		/// <summary>
		/// 层号
		/// </summary>
		public byte Layer => layer;

		/// <summary>
		/// 自己身上的画布，没有就是 null
		/// </summary>
		public Canvas Canvas { get; private set; }

		/// <summary>
		/// 启动
		/// </summary>
		private void Awake()
		{
			Canvas = GetComponent<Canvas>();
		}
	}
}
