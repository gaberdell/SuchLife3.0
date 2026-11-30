using System;
using System.Collections;
using System.IO;
using UnityEngine;

public class InitialWorldSetup : MonoBehaviour
{
    [SerializeField]
    GameObject localPlayerEffects;


    public static uint LocalPlayerNetworkID { get; private set; }
    private static GameObject _localPlayer;
    public static GameObject LocalPlayer { get { return _localPlayer; } private set 
            { _localPlayer = value;
            LocalPlayerNetworkID = (uint)value.GetComponent<PrefabSaveInfo>()?.NetworkId;} }

    //TODO : Change this hackney solution lol
    static GameObject staticLocalPlayerEffects;

    private void Awake() {
        staticLocalPlayerEffects = localPlayerEffects;
    }

    //Note initial world set up needs to be called later in order to ensure all other things have been properly set up before its called
    void Start()
    {
        

        Debug.Log("IsLocalSave? : " + DataService.IsLocalSave);
        if (DataService.IsMultiplayer) {
            return;
        }

        byte[] entitySaveDataBytes = null;

        try {
            entitySaveDataBytes = DataService.LoadEntitySaveData();
        }
        catch (Exception e) {
            Debug.LogError("Error found with attempting to load entity data : " + e.Message);
        }



        StartCoroutine(LoadLocalPlayerThings());

        //Change to be if it actually cant find 
        if (entitySaveDataBytes == null || entitySaveDataBytes.Length == 0) {
            LocalPlayer = SaveablePrefabManager.CreatePrefab("Player", Vector3.zero, 0f);

        } else {
            LocalPlayer = SaveObjectsManager.LocalPlayerFromSaveData;
            Debug.Log("Player from save objects manager : " + LocalPlayer);
        }

#if UNITY_EDITOR
        if (entitySaveDataBytes != null) {
            Debug.Log(entitySaveDataBytes.Length);

            foreach (byte entitySaveData in entitySaveDataBytes) {
                Debug.Log(entitySaveData);
            }
        }
#endif
    }

    public void AddPlayerToGame(GameObject localPlayerPrefab) {
        LocalPlayer = localPlayerPrefab;
        StartCoroutine(LoadLocalPlayerThingsServer());
    }

    IEnumerator LoadLocalPlayerThingsServer() {
        AsyncInstantiateOperation asyncInstantiateOperation = InstantiateAsync(localPlayerEffects);
        while (!asyncInstantiateOperation.isDone) {
            yield return null;
        }
        EventManager.SetLocalGameObjectPlayerAddedToScene(LocalPlayer);
    }

    IEnumerator LoadLocalPlayerThings() {
        AsyncInstantiateOperation asyncInstantiateOperation = InstantiateAsync(localPlayerEffects);
        while (!asyncInstantiateOperation.isDone || LocalPlayer == null) {
            yield return null;
        }
        EventManager.SetLocalGameObjectPlayerAddedToScene(LocalPlayer);
    }
}
