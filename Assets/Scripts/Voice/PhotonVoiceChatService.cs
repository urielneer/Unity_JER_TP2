using UnityEngine;
using Photon.Voice.Unity;
using Photon.Pun;

// Adaptador que quedo en los prefabs Perspective / EnemyCharacter. //
// Antes decidia si transmitir con photonView.IsMine, pero esos PhotonView son de ESCENA //
// (los dos son del Master), asi que el cliente nunca transmitia. Ahora delega en //
// VoiceChatController, que maneja un unico microfono local con push-to-talk. //
public class PhotonVoiceChatService : MonoBehaviour, IVoiceChatService
{
    [SerializeField] private Recorder _voiceRecorder;
    [SerializeField] private PhotonView _photonView;

    public void SetTransmitEnabled(bool isEnabled)
    {
        if (VoiceChatController.Instance != null) VoiceChatController.Instance.SetTransmitEnabled(isEnabled);
    }

    public bool IsTransmitting()
    {
        return VoiceChatController.Instance != null && VoiceChatController.Instance.IsTransmitting();
    }
}
