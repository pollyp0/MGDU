using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Alteruna;
using Alteruna.Trinity;
using UnityEngine;
using UnityEngine.Analytics;
using UnityEngine.CrashReportHandler;
using UnityEngine.SceneManagement;
using Application = UnityEngine.Application;

namespace AlterunaFPS
{
	public sealed class FinalProjectServices : MonoBehaviour
	{
		private const string AnalyticsLogFileName = "final_project_analytics.jsonl";
		private const string BugLogFileName = "final_project_bugs.jsonl";

		private static FinalProjectServices _instance;

		private readonly HashSet<Multiplayer> _subscribedMultiplayers = new HashSet<Multiplayer>();
		private string _sessionId;

		public static FinalProjectServices Instance
		{
			get
			{
				EnsureInstance();
				return _instance;
			}
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void Bootstrap()
		{
			EnsureInstance();
		}

		private static void EnsureInstance()
		{
			if (_instance != null)
			{
				return;
			}

			var serviceObject = new GameObject(nameof(FinalProjectServices));
			_instance = serviceObject.AddComponent<FinalProjectServices>();
			DontDestroyOnLoad(serviceObject);
		}

		private void Awake()
		{
			if (_instance != null && _instance != this)
			{
				Destroy(gameObject);
				return;
			}

			_instance = this;
			_sessionId = Guid.NewGuid().ToString("N");

			CrashReportHandler.enableCaptureExceptions = true;
			CrashReportHandler.logBufferSize = 50;
			CrashReportHandler.SetUserMetadata("project", Application.productName);
			CrashReportHandler.SetUserMetadata("session_id", _sessionId);

			Application.logMessageReceived += HandleLogMessage;
			SceneManager.sceneLoaded += HandleSceneLoaded;

			TrackGameStarted();
		}

		private void OnDestroy()
		{
			if (_instance != this)
			{
				return;
			}

			Application.logMessageReceived -= HandleLogMessage;
			SceneManager.sceneLoaded -= HandleSceneLoaded;

			foreach (var multiplayer in _subscribedMultiplayers)
			{
				if (multiplayer == null)
				{
					continue;
				}

				multiplayer.OnRoomJoined.RemoveListener(HandleRoomJoined);
				multiplayer.OnRoomLeft.RemoveListener(HandleRoomLeft);
				multiplayer.OnOtherUserJoined.RemoveListener(HandleOtherUserJoined);
				multiplayer.OnOtherUserLeft.RemoveListener(HandleOtherUserLeft);
			}

			_subscribedMultiplayers.Clear();
		}

		private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
		{
			TrackEvent("scene_loaded", new Dictionary<string, object>
			{
				{ "scene_name", scene.name },
				{ "scene_index", scene.buildIndex },
				{ "load_mode", mode.ToString() }
			});

			SubscribeToMultiplayers();
		}

		private void SubscribeToMultiplayers()
		{
			foreach (var multiplayer in FindObjectsOfType<Multiplayer>())
			{
				if (multiplayer == null || _subscribedMultiplayers.Contains(multiplayer))
				{
					continue;
				}

				multiplayer.OnRoomJoined.AddListener(HandleRoomJoined);
				multiplayer.OnRoomLeft.AddListener(HandleRoomLeft);
				multiplayer.OnOtherUserJoined.AddListener(HandleOtherUserJoined);
				multiplayer.OnOtherUserLeft.AddListener(HandleOtherUserLeft);
				_subscribedMultiplayers.Add(multiplayer);
			}
		}

		private void HandleRoomJoined(Multiplayer multiplayer, Room room, User user)
		{
			TrackEvent("room_joined", new Dictionary<string, object>
			{
				{ "room_id", room != null ? room.ID.ToString(CultureInfo.InvariantCulture) : "unknown" },
				{ "room_name", room != null ? room.Name : "unknown" },
				{ "user_index", user != null ? user.Index : -1 },
				{ "players", room != null ? room.GetUserCount() : 0 }
			});
		}

		private void HandleRoomLeft(Multiplayer multiplayer)
		{
			TrackEvent("room_left", new Dictionary<string, object>
			{
				{ "connected", multiplayer != null && multiplayer.IsConnected }
			});
		}

		private void HandleOtherUserJoined(Multiplayer multiplayer, User user)
		{
			TrackEvent("player_joined", new Dictionary<string, object>
			{
				{ "user_index", user != null ? user.Index : -1 },
				{ "players", multiplayer != null && multiplayer.CurrentRoom != null ? multiplayer.CurrentRoom.GetUserCount() : 0 }
			});
		}

		private void HandleOtherUserLeft(Multiplayer multiplayer, User user)
		{
			TrackEvent("player_left", new Dictionary<string, object>
			{
				{ "user_index", user != null ? user.Index : -1 },
				{ "players", multiplayer != null && multiplayer.CurrentRoom != null ? multiplayer.CurrentRoom.GetUserCount() : 0 }
			});
		}

		private void HandleLogMessage(string condition, string stackTrace, LogType type)
		{
			if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert)
			{
				return;
			}

			CrashReportHandler.SetUserMetadata("last_error", condition);
			WriteLocalRecord(BugLogFileName, "bug_reported", new Dictionary<string, object>
			{
				{ "log_type", type.ToString() },
				{ "condition", condition },
				{ "stack_trace", stackTrace },
				{ "scene", SceneManager.GetActiveScene().name }
			});

			TrackEvent("bug_reported", new Dictionary<string, object>
			{
				{ "log_type", type.ToString() },
				{ "condition", Trim(condition, 120) },
				{ "scene", SceneManager.GetActiveScene().name }
			});
		}

		public void TrackGameStarted()
		{
			TrackEvent("game_started", new Dictionary<string, object>
			{
				{ "version", Application.version },
				{ "platform", Application.platform.ToString() }
			});
		}

		public void TrackMenuAction(string action, string target)
		{
			TrackEvent("menu_action", new Dictionary<string, object>
			{
				{ "action", action },
				{ "target", target }
			});
		}

		public void TrackDamage(ushort attackerId, int amount)
		{
			TrackEvent("damage_dealt", new Dictionary<string, object>
			{
				{ "attacker_id", attackerId },
				{ "amount", amount }
			});
		}

		public void TrackKill(ushort killerId, ushort victimId)
		{
			TrackEvent("player_killed", new Dictionary<string, object>
			{
				{ "killer_id", killerId },
				{ "victim_id", victimId }
			});
		}

		public void TrackDeath(ushort victimId)
		{
			TrackEvent("player_death", new Dictionary<string, object>
			{
				{ "victim_id", victimId }
			});
		}

		public void ReportHandledException(Exception exception, string context)
		{
			if (exception == null)
			{
				return;
			}

			Debug.LogException(exception);
			CrashReportHandler.SetUserMetadata("handled_exception_context", context);
			WriteLocalRecord(BugLogFileName, "handled_exception", new Dictionary<string, object>
			{
				{ "context", context },
				{ "message", exception.Message },
				{ "stack_trace", exception.StackTrace }
			});
		}

		private static void TrackEvent(string eventName, IDictionary<string, object> parameters)
		{
			EnsureInstance();
			var payload = new Dictionary<string, object>(parameters);
			payload["session_id"] = _instance._sessionId;

			try
			{
				Analytics.CustomEvent(eventName, payload);
			}
			catch (Exception exception)
			{
				Debug.LogWarning($"Analytics event '{eventName}' was saved locally only: {exception.Message}");
			}

			WriteLocalRecord(AnalyticsLogFileName, eventName, payload);
		}

		private static void WriteLocalRecord(string fileName, string eventName, IDictionary<string, object> parameters)
		{
			try
			{
				Directory.CreateDirectory(Application.persistentDataPath);
				File.AppendAllText(Path.Combine(Application.persistentDataPath, fileName), ToJsonLine(eventName, parameters) + Environment.NewLine);
			}
			catch (Exception exception)
			{
				Debug.LogWarning($"Could not write local service log '{fileName}': {exception.Message}");
			}
		}

		private static string ToJsonLine(string eventName, IDictionary<string, object> parameters)
		{
			var fields = new List<string>
			{
				$"\"time\":\"{Escape(DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture))}\"",
				$"\"event\":\"{Escape(eventName)}\""
			};

			foreach (var parameter in parameters)
			{
				fields.Add($"\"{Escape(parameter.Key)}\":\"{Escape(Convert.ToString(parameter.Value, CultureInfo.InvariantCulture))}\"");
			}

			return "{" + string.Join(",", fields) + "}";
		}

		private static string Trim(string value, int maxLength)
		{
			if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
			{
				return value;
			}

			return value.Substring(0, maxLength);
		}

		private static string Escape(string value)
		{
			return string.IsNullOrEmpty(value)
				? string.Empty
				: value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n");
		}
	}
}
