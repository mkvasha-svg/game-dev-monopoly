using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using NetcodeManager = Unity.Netcode.NetworkManager;

namespace Monopoly
{
    public class NetworkManager : MonoBehaviour
    {
        [SerializeField] private int maxPlayers = 4;

        private ISession session;
        private string joinCode = "";
        private string status = "Not connected";
        private bool isBusy;

        private void Update()
        {
            bool connectionLost = session != null && !isBusy
                && NetcodeManager.Singleton != null && !NetcodeManager.Singleton.IsListening;

            if (connectionLost)
            {
                ResetSession("Disconnected");
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 260, 220), GUI.skin.box);
            GUILayout.Label(status);
            GUI.enabled = !isBusy;

            if (session == null)
            {
                DrawLobby();
            }
            else
            {
                DrawRoom();
            }

            GUI.enabled = true;
            GUILayout.EndArea();
        }

        private void DrawLobby()
        {
            if (GUILayout.Button("Create room"))
            {
                CreateRoom();
            }

            GUILayout.Label("Room code:");
            joinCode = GUILayout.TextField(joinCode);

            if (GUILayout.Button("Join"))
            {
                JoinRoom();
            }
        }

        private void DrawRoom()
        {
            GUILayout.Label($"Code: {session.Code}");
            GUILayout.Label($"Players: {session.PlayerCount} / {session.MaxPlayers}");

            if (GUILayout.Button("Copy code"))
            {
                GUIUtility.systemCopyBuffer = session.Code;
            }

            if (GUILayout.Button("Leave"))
            {
                LeaveRoom();
            }
        }

        private async void CreateRoom()
        {
            await RunBusy("Creating room...", "Could not create room", async () =>
            {
                await SignInAsync();
                SessionOptions options = new SessionOptions { MaxPlayers = maxPlayers }.WithRelayNetwork();
                session = await MultiplayerService.Instance.CreateSessionAsync(options);
                status = "You are the host";
            });
        }

        private async void JoinRoom()
        {
            string code = joinCode.Trim().ToUpperInvariant();

            if (code.Length == 0)
            {
                status = "Enter a room code";
                return;
            }

            await RunBusy("Joining...", "Could not join room", async () =>
            {
                await SignInAsync();

                try
                {
                    session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code);
                    status = "Connected";
                }
                catch (SessionException exception) when (IsRejectedCode(exception))
                {
                    status = "Wrong room code";
                    Debug.Log($"Wrong room code: {code} ({exception.Message})");
                }
            });
        }

        private static bool IsRejectedCode(SessionException exception)
        {
            return exception.Error == SessionError.SessionNotFound || exception.Error == SessionError.Unknown;
        }

        private async void LeaveRoom()
        {
            await RunBusy("Leaving...", "Error while leaving", async () =>
            {
                await session.LeaveAsync();
                ResetSession("Not connected");
            });
        }

        private async Task RunBusy(string progressMessage, string errorMessage, Func<Task> action)
        {
            isBusy = true;
            status = progressMessage;

            try
            {
                await action();
            }
            catch (Exception exception)
            {
                status = $"{errorMessage} (see Console)";
                Debug.LogException(exception);
            }
            finally
            {
                isBusy = false;
            }
        }

        private static async Task SignInAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                InitializationOptions options = new InitializationOptions();
                options.SetProfile($"p{(uint)Application.dataPath.GetHashCode()}");
                await UnityServices.InitializeAsync(options);
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
        }

        private void ResetSession(string message)
        {
            session = null;
            status = message;
        }
    }
}
