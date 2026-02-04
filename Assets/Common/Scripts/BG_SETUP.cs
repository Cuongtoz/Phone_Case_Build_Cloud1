using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
using System;



#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace BG_Library.Common
{
	public enum EOAAction
	{
		NONE, RATE, IAP, ATT, NOTIFICATION
	}

	[HideReferenceObjectPicker, HideLabel]
	public class BG_SETUP : MonoBehaviour
	{
		static BG_SETUP ins;
		public static BG_SETUP Ins
		{
			get
			{
				if(ins == null)
                    ins = FindAnyObjectByType<BG_SETUP>();

				return ins;
			}
			private set
			{
				ins = value;
			}
		}

		public static EOAAction OpenAdAction = EOAAction.NONE;

		public bool IsDebugRunTime => isDebugRunTime;
		public bool IsHack => isHack;
		public bool UseAdmobTestID => false;

		[SerializeField, ReadOnly] bool isDebugRunTime;
		[SerializeField, ReadOnly] bool isHack;
		[SerializeField, ReadOnly] bool useAdmobTestID;

		private void Awake()
		{
			DontDestroyOnLoad(gameObject);
			Ins = this;

			if (IsDebugRunTime)
			{
				SRDebug.Init();
			}
		}

#if UNITY_EDITOR
		[BoxGroup("Spawn Status")]
		[ReadOnly]
		[ShowInInspector]
		private string spawnStatus = "Ready";

		[MenuItem("BG/SETUP")]
		private static void SetupBG()
		{
			// Kiểm tra nếu Scene hiện tại không phải là Scene Index 0
			if (SceneManager.GetActiveScene().buildIndex != 0)
			{
				Debug.Log("⚠️ Scene hiện tại không phải là Scene Index 0, bỏ qua SETUP.");
				return;
			}

			// Kiểm tra xem Scene đã có BG_SETUP chưa
			BG_SETUP existingSetup = FindObjectOfType<BG_SETUP>();
			if (existingSetup != null)
			{
				Debug.Log("✅ BG_SETUP đã tồn tại trong Scene, không cần spawn lại.");
				return;
			}

			// Tìm Prefab "BLACKGEMS SETUP" có chứa BG_SETUP
			GameObject setupPrefab = FindPrefabWithComponent("BLACKGEMS SETUP", "BG_SETUP");
			if (setupPrefab != null)
			{
				// Spawn Prefab
				GameObject newSetup = (GameObject)PrefabUtility.InstantiatePrefab(setupPrefab);
				newSetup.transform.position = Vector3.zero;
				Debug.Log("✅ Đã Spawn Prefab BLACKGEMS SETUP thành công!");
			}
			else
			{
				Debug.LogError("❌ Không tìm thấy Prefab 'BLACKGEMS SETUP' có chứa BG_SETUP trong Project!");
			}
		}

		[Button("NET")]
		void SpawnNet() => SpawnPrefab("NET", "AdsManager");

		[Button("NOTIFICATION")]
		void SpawnNotification() => SpawnPrefab("NOTIFICATION", "NotificationManager");

		[Button("IAPManager")]
		void SpawnIAPManager() => SpawnPrefab("IAPManager", "IAPManager");

		[Button("ADJUST")]
		void SpawnAdjust() => SpawnPrefab("Adjust", "Adjust");

		[Button("DEBUG IAP & IAA")]
		void SpawnDebugOverlayCanvas() => SpawnPrefab("Debug Overlay Canvas", "DebugManager");

		public static void SpawnPrefab(string prefabName, string componentName)
		{
			var setup = GameObject.Find("BLACKGEMS SETUP").GetComponent<BG_SETUP>();

			// Kiểm tra nếu đã có object trong scene
			GameObject[] allObjects = FindObjectsOfType<GameObject>();
			List<GameObject> existingObjects = allObjects.Where(obj => HasComponent(obj, componentName)).ToList();

			if (existingObjects.Count > 1)
			{
				// Xóa tất cả các object dư thừa, chỉ giữ lại một
				for (int i = 1; i < existingObjects.Count; i++)
				{
					DestroyImmediate(existingObjects[i]);
				}
				existingObjects = new List<GameObject> { existingObjects[0] }; // Chỉ giữ lại object đầu tiên
				setup.spawnStatus = $"⚠️ Đã xóa bớt {prefabName} dư thừa trong Scene.";
			}

			if (existingObjects.Count == 1)
			{
				// Chuyển object hiện có về làm con của GameObject chứa BG_SETUP
				GameObject existingObject = existingObjects[0];
				existingObject.transform.SetParent(setup.transform);
				existingObject.transform.localPosition = Vector3.zero;
				setup.spawnStatus = $"✅ Đã chuyển {prefabName} thành con của {setup.name}.";
				return;
			}

			// Nếu chưa có, thì spawn prefab mới
			GameObject prefab = FindPrefabWithComponent(prefabName, componentName);
			if (prefab != null)
			{
				GameObject newInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
				newInstance.transform.SetParent(setup.transform);
				newInstance.transform.localPosition = Vector3.zero;
				setup.spawnStatus = $"✅ Đã Spawn Prefab {prefabName} thành công!";
			}
			else
			{
				setup.spawnStatus = $"❌ Không thể Spawn {prefabName} vì chưa thêm module {componentName} vào project!";
			}

			Scene currentScene = SceneManager.GetActiveScene();
			EditorSceneManager.MarkSceneDirty(currentScene);
			EditorSceneManager.SaveScene(currentScene);
		}

		public static void RemovePrefab(string componentName)
		{
			// Kiểm tra nếu đã có object trong scene
			GameObject[] allObjects = FindObjectsOfType<GameObject>();
			List<GameObject> existingObjects = allObjects.Where(obj => HasComponent(obj, componentName)).ToList();

			// Xóa tất cả các object
			for (int i = 0; i < existingObjects.Count; i++)
			{
				DestroyImmediate(existingObjects[i]);
			}

			Scene currentScene = SceneManager.GetActiveScene();
			EditorSceneManager.MarkSceneDirty(currentScene);
			EditorSceneManager.SaveScene(currentScene);
		}

		public static GameObject FindPrefabWithComponent(string prefabName, string componentName)
		{
			// Tìm tất cả các prefab trong project
			string[] guids = AssetDatabase.FindAssets($"{prefabName} t:Prefab");

			foreach (string guid in guids)
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);
				GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

				if (prefab != null && prefab.name == prefabName) // Kiểm tra đúng tên Prefab
				{
					// Kiểm tra nếu có component cụ thể gắn vào (bằng tên component)
					if (HasComponent(prefab, componentName))
					{
						return prefab;
					}
				}
			}

			return null;
		}
		static bool HasComponent(GameObject target, string componentName)
		{
			if (target == null || string.IsNullOrEmpty(componentName))
			{
				return false;
			}

			Component[] components = target.GetComponents<Component>();

			foreach (Component comp in components)
			{
				if (comp != null && comp.GetType().Name == componentName)
				{
					return true;
				}
			}

			return false;
		}

		public static bool CheckPrefab(string prefabName, string componentName)
		{
			// Tìm tất cả các prefab trong project
			string[] guids = AssetDatabase.FindAssets($"{prefabName} t:Prefab");

			foreach (string guid in guids)
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);
				GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

				if (prefab != null && prefab.name == prefabName) // Kiểm tra đúng tên Prefab
				{
					// Kiểm tra nếu có component cụ thể gắn vào (bằng tên component)
					if (HasComponent(prefab, componentName))
					{
						return true;
					}
				}
			}

			return false;
		}

		public static void SetupScene(bool isDebug, bool isHack, bool useAdmobTestId)
		{
			BG_SETUP ins = FindObjectOfType<BG_SETUP>();
			ins.isDebugRunTime = isDebug;
			ins.isHack = isHack;
			ins.useAdmobTestID = useAdmobTestId;

			if (ins.isDebugRunTime)
			{
				SpawnPrefab("Debug Overlay Canvas", "DebugManager");
			}
			else
			{
				RemovePrefab("DebugManager");
			}

			PrefabUtility.RecordPrefabInstancePropertyModifications(ins);
			EditorUtility.SetDirty(ins);

			// Đánh dấu scene hiện tại là dirty
			var scene = ins.gameObject.scene;
			EditorSceneManager.MarkSceneDirty(scene);

			// Lưu lại scene luôn
			EditorSceneManager.SaveScene(scene);
		}

		#region Re-compine Mediation
		[Button("Recompile Mediation")]
		public static void RecompileMediation()
		{
			// AdMob
			bool hasAdmob = Directory.Exists("Assets/GoogleMobileAds");
			SetDefineSymbolAuto("USE_ADMOB_MEDIATION", hasAdmob);

			// Admob Native
			bool hasAdmobNative = Directory.Exists("Assets/GoogleMobileAdsNative");
			SetDefineSymbolAuto("USE_ADMOB_NATIVE", hasAdmobNative);

			// AppLovin MAX
			bool hasMax = Directory.Exists("Assets/MaxSdk");
			SetDefineSymbolAuto("USE_MAX_MEDIATION", hasMax);

			// Android
			bool hasAndroid = HasARRFile("blackgems-lib-release.aar");
			SetDefineSymbolAuto("USE_ANDROID_MEDIATION", hasAndroid);

			// IAP
			bool hasIAP = CheckPrefab("IAPManager", "IAPManager");
			SetDefineSymbolAuto("USE_IAP_LIB", hasIAP);

			// Notification
			bool hasNotification = CheckPrefab("NOTIFICATION", "NotificationManager");
			SetDefineSymbolAuto("USE_NOTIFICATION_LIB", hasNotification);

			Debug.Log($"[MediationDefineConfigurator] RecompileMediation complete. " +
				$"\nAdmob: {hasAdmob}" +
				$"\nNative: {hasAdmobNative}" +
				$"\nMAX: {hasMax}" +
				$"\nANDROID: {hasAndroid}" +
				$"\nIAP: {hasIAP}" +
				$"\nNotification: {hasNotification}"
				);
		}

		public static bool HasARRFile(string fileName)
		{
			// Quét toàn bộ Assets để tìm .aar
			string[] aarFiles = Directory.GetFiles(Application.dataPath, "*.aar", SearchOption.AllDirectories);

			foreach (var file in aarFiles)
			{
				// Normalize path để tránh lỗi phân cách \ và /
				string normalizedPath = file.Replace("\\", "/");

				// Chỉ chấp nhận file nằm trong bất kỳ nhánh nào chứa "Plugins/Android/"
				if (normalizedPath.Contains("Plugins/Android/") &&
					Path.GetFileName(normalizedPath).Equals(fileName, System.StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}

			return false;
		}

		/// <summary>
		/// Kiểm tra xem trong project có tồn tại class theo tên đầy đủ không
		/// </summary>
		/// <param name="fullClassName">Tên đầy đủ (namespace + class), ví dụ: "BG_Library.IAP.IAPManager"</param>
		/// <returns>True nếu có, False nếu không</returns>
		public static bool HasClass(string fullClassName)
		{
			// Quét toàn bộ assembly đã load trong AppDomain
			foreach (System.Reflection.Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
			{
				var type = assembly.GetType(fullClassName, false);
				if (type != null)
				{
					return true;
				}
			}
			return false;
		}

		/// <summary>
		/// Tự động set define cho platform đang được chọn trong Build Settings.
		/// </summary>
		static void SetDefineSymbolAuto(string symbol, bool enable)
		{
			BuildTarget activeTarget = EditorUserBuildSettings.activeBuildTarget;
			BuildTargetGroup targetGroup = BuildTargetGroupFromBuildTarget(activeTarget);

			SetDefineSymbolForGroup(symbol, enable, targetGroup);
		}

		/// <summary>
		/// Cập nhật define symbol cho một platform cụ thể.
		/// </summary>
		static void SetDefineSymbolForGroup(string symbol, bool enable, BuildTargetGroup group)
		{
			string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(group);
			var defineList = new HashSet<string>(defines.Split(';'));

			bool changed = false;

			if (enable)
			{
				if (defineList.Add(symbol))
					changed = true;
			}
			else
			{
				if (defineList.Remove(symbol))
					changed = true;
			}

			if (changed)
			{
				string newDefines = string.Join(";", defineList);
				PlayerSettings.SetScriptingDefineSymbolsForGroup(group, newDefines);
				Debug.Log($"[DefineSymbolUtility] Updated defines for {group}: {newDefines}");
			}
		}

		/// <summary>
		/// Chuyển từ BuildTarget sang BuildTargetGroup.
		/// </summary>
		static BuildTargetGroup BuildTargetGroupFromBuildTarget(BuildTarget target)
		{
			switch (target)
			{
				case BuildTarget.Android:
					return BuildTargetGroup.Android;
				case BuildTarget.iOS:
					return BuildTargetGroup.iOS;
				case BuildTarget.StandaloneWindows:
				case BuildTarget.StandaloneWindows64:
				case BuildTarget.StandaloneOSX:
				case BuildTarget.StandaloneLinux64:
					return BuildTargetGroup.Standalone;
				default:
					Debug.LogWarning($"[DefineSymbolUtility] Chưa hỗ trợ target: {target}");
					return BuildTargetGroup.Unknown;
			}
		}
		#endregion
#endif
	}
}