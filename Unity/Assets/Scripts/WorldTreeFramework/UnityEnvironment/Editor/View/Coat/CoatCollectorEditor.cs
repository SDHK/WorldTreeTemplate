using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using WorldTree;

namespace EditorTool
{
	/// <summary>
	/// 视图外套收集器编辑器：反射 View 字段并重建 prefab 元素映射。
	/// </summary>
	[CustomEditor(typeof(CoatCollector))]
	public class CoatCollectorEditor : Editor
	{
		private const BindingFlags FieldFlags = BindingFlags.Public | BindingFlags.Instance;

		/// <summary>
		/// 根上固定的层数。
		/// </summary>
		private const int LayerSlotCount = 8;

		/// <summary>
		/// View 类型到默认平台组件。
		/// </summary>
		private static readonly Dictionary<Type, Type> DefaultCoatTypes = new Dictionary<Type, Type>
		{
			{ typeof(ViewLayer), typeof(CoatLayer) },
			{ typeof(ViewText), typeof(Text) },
			{ typeof(ViewButton), typeof(Button) },
			{ typeof(ViewImage), typeof(Image) },
		};

		/// <summary>
		/// 面板上可选的组件类型。
		/// </summary>
		private static readonly Type[] CoatTypeOptions =
		{
			typeof(CoatLayer),
			typeof(CoatCollector),
			typeof(Text),
			typeof(Button),
			typeof(Image),
		};

		/// <summary>
		/// 是否允许手动增删和改键
		/// </summary>
		private bool editTargets;

		public override void OnInspectorGUI()
		{
			serializedObject.Update();
			DrawPropertiesExcluding(serializedObject, "m_Script", "viewTypeName", "entries");

			bool viewTypeChanged = DrawViewTypePopup();
			serializedObject.ApplyModifiedProperties();

			CoatCollector collector = (CoatCollector)target;

			if (viewTypeChanged)
			{
				Rebuild(collector);
				serializedObject.Update();
			}

			EditorGUILayout.Space();
			if (GUILayout.Button("重建收集列表"))
			{
				Rebuild(collector);
				serializedObject.Update();
			}

			DrawEntries();
			serializedObject.ApplyModifiedProperties();

			EditorGUILayout.Space();
			EditorGUILayout.HelpBox(
				"在子级里按字段名称查找，碰到带收集器的子物体就停下它、不再往下。每行先选组件类型。拖入对应组件直接写入；拖入物体则取该组件，没有就不写入。",
				MessageType.Info);
		}

		/// <summary>
		/// 绘制收集列表。手动编辑时可以增删，并修改类型、名称和组件。
		/// </summary>
		private void DrawEntries()
		{
			SerializedProperty entries = serializedObject.FindProperty("entries");
			FillMissingTypes(entries);

			EditorGUILayout.Space();
			editTargets = EditorGUILayout.ToggleLeft("编辑", editTargets);

			if (entries.arraySize == 0)
			{
				EditorGUILayout.LabelField("空");
			}
			else
			{
				HashSet<string> duplicated = DuplicatedKeys(entries);
				if (duplicated.Count > 0)
				{
					string text = string.Join("、", duplicated.OrderBy(key => key));
					EditorGUILayout.HelpBox($"名称 {text} 重复，这些行不会写入查找表。", MessageType.Error);
				}

				for (int i = 0; i < entries.arraySize; i++)
				{
					if (DrawEntry(entries, i, duplicated))
					{
						break;
					}
				}
			}

			if (editTargets && GUILayout.Button("添加一行"))
			{
				int index = entries.arraySize;
				entries.arraySize = index + 1;
				SerializedProperty item = entries.GetArrayElementAtIndex(index);
				item.FindPropertyRelative("Key").stringValue = string.Empty;
				item.FindPropertyRelative("Target").objectReferenceValue = null;
				item.FindPropertyRelative("CoatTypeName").stringValue = string.Empty;
			}
		}

		/// <summary>
		/// 旧数据还没有类型时，按字段默认类型或已挂目标补上。
		/// </summary>
		private void FillMissingTypes(SerializedProperty entries)
		{
			CoatCollector collector = (CoatCollector)target;
			for (int i = 0; i < entries.arraySize; i++)
			{
				SerializedProperty item = entries.GetArrayElementAtIndex(i);
				SerializedProperty typeName = item.FindPropertyRelative("CoatTypeName");
				if (!string.IsNullOrEmpty(typeName.stringValue) && ParseCoatType(typeName.stringValue) != null) continue;

				Type inferred = InferCoatType(
					collector,
					item.FindPropertyRelative("Key").stringValue,
					item.FindPropertyRelative("Target").objectReferenceValue);
				if (inferred != null) typeName.stringValue = inferred.Name;
			}
		}

		/// <summary>
		/// 绘制一行。删掉这一行时返回 true，调用方结束本帧循环。
		/// </summary>
		private bool DrawEntry(SerializedProperty entries, int index, HashSet<string> duplicated)
		{
			CoatCollector collector = (CoatCollector)this.target;
			SerializedProperty item = entries.GetArrayElementAtIndex(index);
			SerializedProperty key = item.FindPropertyRelative("Key");
			SerializedProperty targetProperty = item.FindPropertyRelative("Target");
			SerializedProperty typeProperty = item.FindPropertyRelative("CoatTypeName");

			Type coatType = ParseCoatType(typeProperty.stringValue);
			Type defaultType = FindDefaultCoatType(collector, key.stringValue);
			bool missing = targetProperty.objectReferenceValue == null;
			bool duplicate = !string.IsNullOrEmpty(key.stringValue) && duplicated.Contains(key.stringValue);
			bool wrongType = coatType == null
				|| (!missing && !coatType.IsInstanceOfType(targetProperty.objectReferenceValue))
				|| (defaultType != null && coatType != defaultType);

			Color oldColor = GUI.color;
			Color oldBackground = GUI.backgroundColor;
			if (missing || duplicate || wrongType)
			{
				GUI.color = new Color(1f, 0.35f, 0.35f);
				GUI.backgroundColor = new Color(1f, 0.55f, 0.55f);
			}

			EditorGUILayout.BeginHorizontal();
			using (new EditorGUI.DisabledScope(!editTargets))
			{
				int current = IndexOfCoatType(coatType);
				int popupIndex = current < 0 ? 0 : current + 1;
				int selected = EditorGUILayout.Popup(popupIndex, CoatTypeLabels(), GUILayout.Width(110));
				if (editTargets && selected != popupIndex)
				{
					if (selected <= 0)
					{
						typeProperty.stringValue = string.Empty;
						coatType = null;
					}
					else
					{
						Type nextType = CoatTypeOptions[selected - 1];
						typeProperty.stringValue = nextType.Name;
						coatType = nextType;
						UnityEngine.Object currentTarget = targetProperty.objectReferenceValue;
						if (currentTarget != null && !nextType.IsInstanceOfType(currentTarget))
						{
							targetProperty.objectReferenceValue = CoatOf(nextType, currentTarget);
						}
					}
				}

				if (editTargets)
				{
					string nextKey = EditorGUILayout.TextField(key.stringValue, GUILayout.Width(100));
					if (nextKey != key.stringValue) key.stringValue = nextKey;
				}
				else
				{
					EditorGUILayout.SelectableLabel(
						key.stringValue,
						GUILayout.Width(100),
						GUILayout.Height(EditorGUIUtility.singleLineHeight));
				}

				UnityEngine.Object targetValue = EditorGUILayout.ObjectField(
					targetProperty.objectReferenceValue,
					coatType ?? typeof(UnityEngine.Object),
					true);
				if (editTargets && !ReferenceEquals(targetValue, targetProperty.objectReferenceValue))
				{
					if (targetValue == null) targetProperty.objectReferenceValue = null;
					else
					{
						UnityEngine.Object coat = CoatOf(coatType, targetValue);
						if (coat != null) targetProperty.objectReferenceValue = coat;
					}
				}
			}

			bool removed = false;
			if (editTargets && GUILayout.Button("删", GUILayout.Width(28)))
			{
				entries.DeleteArrayElementAtIndex(index);
				removed = true;
			}

			EditorGUILayout.EndHorizontal();
			GUI.color = oldColor;
			GUI.backgroundColor = oldBackground;
			return removed;
		}

		/// <summary>
		/// 统计出现多次的名称。
		/// </summary>
		private static HashSet<string> DuplicatedKeys(SerializedProperty entries)
		{
			Dictionary<string, int> countDict = new Dictionary<string, int>();
			for (int i = 0; i < entries.arraySize; i++)
			{
				SerializedProperty item = entries.GetArrayElementAtIndex(i);
				string key = item.FindPropertyRelative("Key").stringValue;
				if (string.IsNullOrEmpty(key)) continue;
				countDict.TryGetValue(key, out int count);
				countDict[key] = count + 1;
			}

			HashSet<string> duplicated = new HashSet<string>();
			foreach (KeyValuePair<string, int> pair in countDict)
			{
				if (pair.Value > 1) duplicated.Add(pair.Key);
			}

			return duplicated;
		}

		/// <summary>
		/// 绘制 View 类型选择
		/// </summary>
		private bool DrawViewTypePopup()
		{
			List<Type> viewTypes = TypeCache.GetTypesDerivedFrom<ViewObject>()
				.Where(type => !type.IsAbstract)
				.OrderBy(type => type.FullName)
				.ToList();

			List<string> options = new List<string> { "自动（使用 prefab 名）" };
			options.AddRange(viewTypes.Select(type => type.FullName));

			SerializedProperty viewTypeProperty = serializedObject.FindProperty("viewTypeName");
			int current = 0;
			if (!string.IsNullOrEmpty(viewTypeProperty.stringValue))
			{
				int index = viewTypes.FindIndex(type =>
					type.FullName == viewTypeProperty.stringValue ||
					type.Name == viewTypeProperty.stringValue);
				if (index >= 0) current = index + 1;
			}

			int selected = EditorGUILayout.Popup("View 类型", current, options.ToArray());
			bool changed = selected != current;
			if (selected == 0) viewTypeProperty.stringValue = string.Empty;
			else viewTypeProperty.stringValue = viewTypes[selected - 1].FullName;

			// 选择“自动”时只改字段，不立即反射；具体类型选择后自动重建。
			return changed && selected > 0;
		}

		private static void Rebuild(CoatCollector collector)
		{
			Type viewType = ResolveViewType(collector);
			if (viewType == null)
			{
				Debug.LogError($"找不到 View 类型：{collector.ViewTypeName ?? collector.name}");
				return;
			}

			List<CoatCollector.Entry> nameRows = new List<CoatCollector.Entry>();
			FieldInfo[] fields = viewType.GetFields(FieldFlags);

			foreach (FieldInfo field in fields)
			{
				if (!TryGetWidgetType(field.FieldType, out Type widgetType)) continue;

				string key = field.Name;
				Type coatType = GetDefaultCoatType(widgetType);
				if (coatType == null)
				{
					Debug.LogWarning($"字段 {viewType.Name}.{field.Name} 没有默认平台组件类型，需要手动挂载。");
					nameRows.Add(new CoatCollector.Entry { Key = key });
					continue;
				}

				CoatCollector.Entry row = new CoatCollector.Entry
				{
					Key = key,
					CoatTypeName = coatType.Name,
				};

				Transform targetTransform = FindInBounds(collector.transform, key, out int count);
				if (count > 1)
				{
					Debug.LogWarning($"字段 {viewType.Name}.{field.Name} 在收集边界内有 {count} 个同名节点，需要手动挂载。");
					nameRows.Add(row);
					continue;
				}

				if (targetTransform == null)
				{
					Debug.LogWarning($"字段 {viewType.Name}.{field.Name} 找不到同名节点，需要手动挂载。");
					nameRows.Add(row);
					continue;
				}

				Component component = targetTransform.GetComponent(coatType);
				if (component == null)
				{
					Debug.LogWarning($"节点 {key} 找不到组件：{coatType.Name}，需要手动挂载。");
					nameRows.Add(row);
					continue;
				}

				row.Target = component;
				nameRows.Add(row);
			}

			EnsureRootLayers(collector, viewType, nameRows);
			KeepTargets(collector, nameRows);
			if (nameRows.Count == 0)
			{
				Debug.LogWarning($"View {viewType.Name} 没有收集到任何字段。");
			}

			List<CoatCollector.Entry> entries = nameRows;

			Undo.RecordObject(collector, "Rebuild CoatCollector");

			SerializedObject serializedObject = new SerializedObject(collector);
			SerializedProperty viewTypeProperty = serializedObject.FindProperty("viewTypeName");
			if (string.IsNullOrEmpty(viewTypeProperty.stringValue))
			{
				viewTypeProperty.stringValue = viewType.FullName;
			}

			SerializedProperty entriesProperty = serializedObject.FindProperty("entries");
			entriesProperty.arraySize = entries.Count;
			for (int i = 0; i < entries.Count; i++)
			{
				SerializedProperty item = entriesProperty.GetArrayElementAtIndex(i);
				item.FindPropertyRelative("Key").stringValue = entries[i].Key ?? string.Empty;
				item.FindPropertyRelative("Target").objectReferenceValue = entries[i].Target;
				item.FindPropertyRelative("CoatTypeName").stringValue = entries[i].CoatTypeName ?? string.Empty;
			}

			serializedObject.ApplyModifiedProperties();
			EditorUtility.SetDirty(collector);
		}

		/// <summary>
		/// 同名的旧目标留着。新建的行如果还没找到物体，就用这个目标。类型不对的不留。
		/// </summary>
		private static void KeepTargets(CoatCollector collector, List<CoatCollector.Entry> rows)
		{
			Dictionary<string, CoatCollector.Entry> kept = new Dictionary<string, CoatCollector.Entry>();
			foreach (CoatCollector.Entry entry in collector.Entries)
			{
				if (entry == null || string.IsNullOrEmpty(entry.Key)) continue;
				if (!kept.ContainsKey(entry.Key)) kept[entry.Key] = entry;
			}

			foreach (CoatCollector.Entry row in rows)
			{
				if (string.IsNullOrEmpty(row.Key)) continue;
				if (!kept.TryGetValue(row.Key, out CoatCollector.Entry old)) continue;

				if (string.IsNullOrEmpty(row.CoatTypeName) && !string.IsNullOrEmpty(old.CoatTypeName))
				{
					row.CoatTypeName = old.CoatTypeName;
				}

				if (row.Target != null || old.Target == null) continue;
				Type coatType = ParseCoatType(row.CoatTypeName) ?? FindDefaultCoatType(collector, row.Key);
				if (coatType == null || !coatType.IsInstanceOfType(old.Target)) continue;
				row.Target = old.Target;
			}
		}

		/// <summary>
		/// 在本收集器边界内按名字找物体。
		/// 带 CoatCollector 的子物体收自己，不进它的子级。同名多于一个时不猜。
		/// </summary>
		private static Transform FindInBounds(Transform root, string key, out int count)
		{
			List<Transform> matches = new List<Transform>();
			CollectNamed(root, key, matches);
			count = matches.Count;
			if (count == 1) return matches[0];
			return null;
		}

		/// <summary>
		/// 收集边界内的同名物体。
		/// </summary>
		private static void CollectNamed(Transform root, string key, List<Transform> matches)
		{
			for (int i = 0; i < root.childCount; i++)
			{
				Transform child = root.GetChild(i);
				// 这个子物体有收集器就不往下找了。
				if (child.GetComponent<CoatCollector>() != null) continue;
				if (child.name == key) matches.Add(child);
				CollectNamed(child, key, matches);
			}
		}

		/// <summary>
		/// 根没有层字段。按名称补上 Layer0 到 Layer7，在边界内找已有节点，已经拖好的目标留着。
		/// </summary>
		private static void EnsureRootLayers(CoatCollector collector, Type viewType, List<CoatCollector.Entry> rows)
		{
			if (viewType != typeof(ViewRoot)) return;

			HashSet<string> keys = new HashSet<string>();
			foreach (CoatCollector.Entry row in rows)
			{
				if (!string.IsNullOrEmpty(row.Key)) keys.Add(row.Key);
			}

			for (int layer = 0; layer < LayerSlotCount; layer++)
			{
				string key = "Layer" + layer;
				if (!keys.Add(key)) continue;

				CoatCollector.Entry row = new CoatCollector.Entry
				{
					Key = key,
					CoatTypeName = typeof(CoatLayer).Name,
				};
				Transform targetTransform = FindInBounds(collector.transform, key, out int count);
				if (count > 1)
				{
					Debug.LogWarning($"根层 {key} 在收集边界内有 {count} 个同名节点，需要手动挂载。");
				}
				else if (targetTransform != null)
				{
					Component component = targetTransform.GetComponent<CoatLayer>();
					if (component == null)
					{
						Debug.LogWarning($"节点 {key} 找不到组件：{nameof(CoatLayer)}，需要手动挂载。");
					}
					else
					{
						row.Target = component;
					}
				}

				rows.Add(row);
			}
		}

		private static Type ResolveViewType(CoatCollector collector)
		{
			string typeName = collector.ViewTypeName;
			if (string.IsNullOrEmpty(typeName)) typeName = collector.name;

			foreach (Type type in TypeCache.GetTypesDerivedFrom<ViewObject>())
			{
				if (type.Name == typeName || type.FullName == typeName) return type;
			}

			// 允许只填短名时，与 prefab 名匹配。
			foreach (Type type in TypeCache.GetTypesDerivedFrom<ViewObject>())
			{
				if (type.Name == collector.name) return type;
			}

			return null;
		}

		private static bool TryGetWidgetType(Type fieldType, out Type widgetType)
		{
			widgetType = null;
			if (!fieldType.IsGenericType) return false;
			if (fieldType.GetGenericTypeDefinition() != typeof(NodeRef<>))
			{
				return false;
			}

			Type valueType = fieldType.GetGenericArguments()[0];
			if (!typeof(View).IsAssignableFrom(valueType)) return false;
			widgetType = valueType;
			return true;
		}

		/// <summary>
		/// 拖进来的已经是对应组件就直接用。拖进来的是物体时，从上面取这个类型的组件。找不到就不写入。
		/// </summary>
		private static UnityEngine.Object CoatOf(Type coatType, UnityEngine.Object dropped)
		{
			if (coatType == null)
			{
				Debug.LogWarning("还没有选择组件类型，未写入");
				return null;
			}

			if (coatType.IsInstanceOfType(dropped)) return dropped;

			GameObject body = dropped as GameObject;
			if (body == null && dropped is Component component) body = component.gameObject;
			if (body == null)
			{
				Debug.LogWarning($"拖进来的不是 {coatType.Name}，也不是物体，未写入");
				return null;
			}

			Component coat = body.GetComponent(coatType);
			if (coat != null) return coat;
			Debug.LogWarning($"物体 {body.name} 上没有 {coatType.Name}，未写入");
			return null;
		}

		/// <summary>
		/// 这一行当前应使用的组件类型。先看已存类型，再看字段默认，再看已挂目标。
		/// </summary>
		private static Type InferCoatType(CoatCollector collector, string key, UnityEngine.Object target)
		{
			Type defaultType = FindDefaultCoatType(collector, key);
			if (defaultType != null) return defaultType;
			if (target == null) return null;

			for (int i = 0; i < CoatTypeOptions.Length; i++)
			{
				if (CoatTypeOptions[i].IsInstanceOfType(target)) return CoatTypeOptions[i];
			}

			return null;
		}

		/// <summary>
		/// 这个名称按 View 字段或层收集器得到的默认组件类型。
		/// </summary>
		private static Type FindDefaultCoatType(CoatCollector collector, string key)
		{
			Type viewType = ResolveViewType(collector);
			if (viewType == null) return null;
			if (viewType == typeof(ViewRoot) || typeof(ViewLayer).IsAssignableFrom(viewType)) return typeof(CoatLayer);

			FieldInfo field = viewType.GetField(key, FieldFlags);
			if (field == null || !TryGetWidgetType(field.FieldType, out Type widgetType)) return null;
			return GetDefaultCoatType(widgetType);
		}

		/// <summary>
		/// 按字典取默认平台组件。子类沿父类找。
		/// </summary>
		private static Type GetDefaultCoatType(Type widgetType)
		{
			if (widgetType == null) return null;
			if (DefaultCoatTypes.TryGetValue(widgetType, out Type coatType)) return coatType;

			foreach (KeyValuePair<Type, Type> pair in DefaultCoatTypes)
			{
				if (pair.Key.IsAssignableFrom(widgetType)) return pair.Value;
			}

			return null;
		}

		private static Type ParseCoatType(string typeName)
		{
			if (string.IsNullOrEmpty(typeName)) return null;
			for (int i = 0; i < CoatTypeOptions.Length; i++)
			{
				Type type = CoatTypeOptions[i];
				if (type.Name == typeName || type.FullName == typeName) return type;
			}

			return null;
		}

		private static int IndexOfCoatType(Type coatType)
		{
			if (coatType == null) return -1;
			for (int i = 0; i < CoatTypeOptions.Length; i++)
			{
				if (CoatTypeOptions[i] == coatType) return i;
			}

			return -1;
		}

		private static string[] CoatTypeLabels()
		{
			string[] labels = new string[CoatTypeOptions.Length + 1];
			labels[0] = "未选";
			for (int i = 0; i < CoatTypeOptions.Length; i++) labels[i + 1] = CoatTypeOptions[i].Name;
			return labels;
		}
	}
}
