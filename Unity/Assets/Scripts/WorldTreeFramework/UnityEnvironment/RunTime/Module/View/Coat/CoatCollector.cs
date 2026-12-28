using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorldTree
{
	/// <summary>
	/// 视图外套收集器：挂在这一级根上，保存名字到平台对象的映射。
	/// </summary>
	[DisallowMultipleComponent]
	public class CoatCollector : MonoBehaviour
	{
		/// <summary>
		/// 收集项
		/// </summary>
		[Serializable]
		public class Entry
		{
			/// <summary>
			/// 查找名。和视图上的 ViewName 对上。
			/// </summary>
			public string Key;

			/// <summary>
			/// 平台对象
			/// </summary>
			public UnityEngine.Object Target;

			/// <summary>
			/// 这一项要收的组件类型名。空着时由编辑器按字段或已挂目标补上。
			/// </summary>
			public string CoatTypeName;
		}

		/// <summary>
		/// 目标 View 类型名
		/// </summary>
		[SerializeField]
		private string viewTypeName;

		/// <summary>
		/// 收集项
		/// </summary>
		[SerializeField]
		private Entry[] entries = Array.Empty<Entry>();

		/// <summary>
		/// 运行时名字查找表。重名的不进入表。
		/// </summary>
		private Dictionary<string, UnityEngine.Object> mapDict;

		/// <summary>
		/// 目标 View 类型名
		/// </summary>
		public string ViewTypeName
		{
			get => viewTypeName;
			set
			{
				viewTypeName = value;
				mapDict = null;
			}
		}

		/// <summary>
		/// 收集项
		/// </summary>
		public IReadOnlyList<Entry> Entries => entries;

		/// <summary>
		/// 按名字获取平台对象。重名的查不到。
		/// </summary>
		public bool TryGet(string key, out UnityEngine.Object target)
		{
			BuildMap();
			return mapDict.TryGetValue(key, out target);
		}

		/// <summary>
		/// 按名字获取平台组件
		/// </summary>
		public bool TryGet<T>(string key, out T target)
			where T : UnityEngine.Object
		{
			if (TryGet(key, out UnityEngine.Object value) && value is T result)
			{
				target = result;
				return true;
			}

			target = null;
			return false;
		}

		/// <summary>
		/// Awake
		/// </summary>
		private void Awake() => BuildMap();

		/// <summary>
		/// 序列化变化后重建
		/// </summary>
		private void OnValidate() => mapDict = null;

		/// <summary>
		/// 构建查找表
		/// </summary>
		private void BuildMap()
		{
			if (mapDict != null) return;

			mapDict = new Dictionary<string, UnityEngine.Object>(entries.Length);
			Dictionary<string, int> countDict = new Dictionary<string, int>();
			for (int i = 0; i < entries.Length; i++)
			{
				Entry entry = entries[i];
				if (entry == null || string.IsNullOrEmpty(entry.Key)) continue;
				countDict.TryGetValue(entry.Key, out int count);
				countDict[entry.Key] = count + 1;
			}

			for (int i = 0; i < entries.Length; i++)
			{
				Entry entry = entries[i];
				if (entry == null || string.IsNullOrEmpty(entry.Key)) continue;
				if (countDict[entry.Key] != 1) continue;
				mapDict[entry.Key] = entry.Target;
			}
		}
	}
}
