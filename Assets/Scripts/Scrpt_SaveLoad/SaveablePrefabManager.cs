using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ConstrainedExecution;
using UnityEngine;

//https://stackoverflow.com/questions/4854207/get-a-specific-bit-from-byte
//Gotten from this with a lil modification


//https://stackoverflow.com/questions/10966331/two-way-bidirectional-dictionary-in-c
//Got the flip Dictionary part from this Hasan Baidoun

public class SaveablePrefabManager : MonoBehaviour {
    static private SaveablePrefabManager instance;

    static private string RESOURCE_LOCATION = "SaveablePrefabs/";

    // Removed unnecessary Prefab variables, now does everything at runtime
    // This means that we can add more Prefabs without having to add more variables here
    static private string ITEM_NAME = "Item";

    // Private variable storing the ID of the Player Prefab, can be accessed via observer
    static private byte PlayerPrefabID;

    // Consolidated the Prefabs variables into an array
    static GameObject[] ALL_PREFABS;

    //Maybe make this into a two way dictionary type?
    static public Dictionary<byte[], GameObject> ByteToPrefabKey { get; private set; }
    static Dictionary<GameObject, byte[]> PrefabToByteKey;

    static public Dictionary<string, GameObject> StringToPrefabKey { get; private set; }

    static public List<GameObject> SaveablePrefabs { get; private set; }

    //Set this later as a massive array why use dictionary overhead
    static public Dictionary<uint, GameObject> NetworkIdsPrefabs {get; private set;}
    static public Dictionary<uint, PrefabSaveInfo> NetworkIdsSaveInfoCache { get; private set; }

    static uint MAX_BYTES_FOR_ENTITIES = 1024;

    uint numberOfActiveEntities = 0;
    static byte[] currentlyActiveEntities;

    // Allows access to Player Prefab ID
    public static byte GetPlayerPrefabID() { return PlayerPrefabID; }

    static bool retrieveIsActiveEntity(uint location)
    {
        byte exactByte = currentlyActiveEntities[location / 8];

        byte byteLocation = (byte)(location % 8);

        byte oneByte = 1;

        //Bit shift black magic
        return (exactByte & (oneByte << byteLocation)) != 0;
    }

    static bool retrieveIsActiveEntitySafe(uint location) {
        if (1 + location / 8 > currentlyActiveEntities.Length) {
            return false;
        }
        return retrieveIsActiveEntity(location);
    }

    static void removeLocation(uint location)
    {
        byte byteComplement = (byte) ~(1 << ((byte)location % 8));

        currentlyActiveEntities[location / 8] &= byteComplement;
    }


    static void addLocation(uint location) {
        byte byteLocation = (byte)(1 << ((byte)location % 8));

        currentlyActiveEntities[location / 8] |= byteLocation;
    }
    static void addLocationSafe(uint location)
    {
        uint newSize = 1 + location / 8;
        if (newSize > currentlyActiveEntities.Length) {
            Array.Resize<byte>(ref currentlyActiveEntities, (int)newSize);
        }

        addLocation(location);
    }

    static uint getUnoccupiedId()
    {
        uint unoccupiedId = 0;
        while (retrieveIsActiveEntity(unoccupiedId))
        {
            unoccupiedId++;
            if (unoccupiedId >= 8*currentlyActiveEntities.Length)
            {
                Array.Resize<byte>(ref currentlyActiveEntities, currentlyActiveEntities.Length + 1);
            }
        }

        return unoccupiedId;
    }

    static public void DeletePrefab(uint id) {
        GameObject prefab = NetworkIdsPrefabs[id];
        DeletePrefab(prefab);
    }

    static public void DeletePrefab(GameObject prefab)
    {
        PrefabSaveInfo entity = prefab.GetComponent<PrefabSaveInfo>();

        if (entity != null)
        {
            removeLocation(entity.NetworkId);

        }

        SaveablePrefabs.Remove(prefab);
        NetworkIdsPrefabs.Remove(entity.NetworkId);
        NetworkIdsSaveInfoCache.Remove(entity.NetworkId);

        EventManager.SetPrefabRemovedFromScene(prefab);

        Destroy(prefab);
    }

    static public GameObject CreatePrefab(GameObject prefab, Vector3 position, float rotationZ, uint? id = null, bool isQuiet = false)
    {
        //Maybe use object pooling
        GameObject newObject = Instantiate(prefab, position, Quaternion.Euler(0f,0f,rotationZ));

        PrefabSaveInfo entity = newObject.gameObject.AddComponent<PrefabSaveInfo>();
        entity.PrefabId = PrefabToByteKey[prefab];

        if (id == null) {
            entity.NetworkId = getUnoccupiedId();
        }
        else {
            Debug.Log("Id of thing we trying to add : " + id);
            uint idReal = (uint)id;

            if (retrieveIsActiveEntitySafe(idReal)) {
                throw new Exception("Already exsists exception :sob:");
            }
            entity.NetworkId = idReal;
        }

        addLocationSafe(entity.NetworkId);
;
        SaveablePrefabs.Add(newObject);
        NetworkIdsPrefabs.Add(entity.NetworkId, newObject);
        NetworkIdsSaveInfoCache.Add(entity.NetworkId, entity);

        if (!isQuiet) {
            EventManager.SetPrefabAddedToScene(newObject);
        }

        return newObject;
    }

    static public GameObject CreatePrefab(string prefabName, uint? id = null, bool isQuiet = false)
    {
        return CreatePrefab(StringToPrefabKey[prefabName], Vector3.zero, 0f, id, isQuiet);
    }

    public static GameObject CreatePrefab(string prefabName, Vector3 position, float rotationZ, uint? id = null, bool isQuiet = false)
    {
        return CreatePrefab(StringToPrefabKey[prefabName], position, rotationZ, id, isQuiet);
    }

    public static GameObject CreatePrefab(byte[] prefabId, Vector3 position, float rotationZ, uint? id = null, bool isQuiet = false)
    {
        ByteArrayPrint.PrintByteArray(prefabId, "Attempting to grab : ");
        return CreatePrefab(ByteToPrefabKey[prefabId], position, rotationZ, id, isQuiet);
    }

#if UNITY_EDITOR
    //Only used for testing creating stuff through the editor
    public void EDITOR_SETUP() {
        OnSuccessfulAwake();
    }

#endif

    //wtf this here?!
    /*private void OnEnable() {
        EventManager.LocalGameObjectPlayerAddedToScene += clearSaveablePrefabs;
    }
    */
    private void OnDisable() {
        //EventManager.LocalGameObjectPlayerAddedToScene -= clearSaveablePrefabs;
        SaveablePrefabs.Clear();
    }

    void clearSaveablePrefabs(GameObject player) {
        SaveablePrefabs.Clear();
    }

    void OnSuccessfulAwake()
    {
        SaveablePrefabs = new List<GameObject>();
        currentlyActiveEntities = new byte[1] { 0 };

        // Uses LoadAll instead of Load'ing each Prefab separately
        // LoadAll is recursive, allowing Prefabs to be placed within directories
        // After Loading All, adds every Prefab to the appropiate Dictionaries
        ALL_PREFABS = Resources.LoadAll<GameObject>(RESOURCE_LOCATION);
        ByteToPrefabKey = new Dictionary<byte[], GameObject>(new ByteArrayComparer());
        StringToPrefabKey = new Dictionary<string, GameObject>();
        
        int count = 0;
        for (; count < ALL_PREFABS.Length; ++count)
        {
            GameObject cur = ALL_PREFABS[count];
            ByteToPrefabKey.Add(new byte[1] { (byte)(count+1) }, cur);
            Debug.Log($"Adding number {count} : with name {cur}");
            StringToPrefabKey.Add(cur.name, cur);
            if (cur.name == "Player") { PlayerPrefabID = (byte)(count+1); }
            Debug.Log(cur.name);
        }

        PrefabToByteKey = ByteToPrefabKey.ToDictionary((i) => i.Value, (i) => i.Key);

        NetworkIdsPrefabs = new Dictionary<uint, GameObject>();
        NetworkIdsSaveInfoCache = new Dictionary<uint, PrefabSaveInfo>();
    }
    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            OnSuccessfulAwake();
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
