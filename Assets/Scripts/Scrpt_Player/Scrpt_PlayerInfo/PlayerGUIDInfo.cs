using System;
using System.Reflection;
using TMPro;
using UnityEngine;

[SaveableComponent("Player GUID Info")]
public class PlayerGUIDInfo : MonoBehaviour
{
    [Saveable("GUID As bytes", true)]
    public Guid PlayerGUID;

    [Saveable("Player Username As Bytes")]
    public string PlayerUsername;

    [SerializeField]
    TextMeshPro textToCopy;

    [SerializeField]
    Vector3 textOffset;

#if UNITY_STANDALONE
    TextMeshPro userNameUI;
#endif

    private void Start() {
        if (PlayerUsername == null) {
            PlayerUsername = "";
        }

#if UNITY_STANDALONE
        //TODO : Set up  something for name tag Resources.LoadAll<GameObject>(RESOURCE_LOCATION);

        userNameUI = Instantiate(textToCopy, transform.position + textOffset, Quaternion.identity, transform.parent);
        userNameUI.text = PlayerUsername;
#endif
    }

#if UNITY_STANDALONE
    private void Update() {
        //TODO : Fix this so we don't have to do it like this :skull:
        userNameUI.text = PlayerUsername;
        userNameUI.transform.position = transform.position + textOffset;
    }
#endif
}
