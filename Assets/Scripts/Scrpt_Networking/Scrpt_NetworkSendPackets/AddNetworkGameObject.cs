using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.XR;

/*
Sent from Server to Clients
TCP : Add game object to the scene
 0      7 8     15 16    23 24    31 32    39 40    47 48    55         
+--------+--------+--------+--------+--------+--------+-. .  . +--------+
|ENUM_ADD|             NETWORK_ID            |  ID_OF_PREFAB   |   00   |
+--------+--------+--------+--------+--------+--------+--------+--------+
|        PLAYER_POS_X_FLOAT         |        PLAYER_POS_Y_FLOAT         |
+--------+--------+--------+--------+--------+--------+--------+--------+
|        PLAYER_ROT_Z_FLOAT         |      REST_OF_SERIALIZED_DATA      
+--------+--------+--------+--------+--------+--------+--------+-- . .  .
*/

public class AddNetworkGameObject : BaseNetworkSendPacket {
    //Vars used by both
    private SaveObjectsManager saveLoad;
    private uint itemId;
    private byte[] prefabId;
    private float gameObjectPosX;
    private float gameObjectPosY;
    private float gameObjectRotation;
    private byte[] specificBytes;

    //Vars needed to send over
    private GameObject gameObjectToSend;

    //Vars needed for send back

    public override int RequiredBytesToUse { get; protected set; } = 19;

    public override bool IsCompatible(SetValuesInPacketParams pP) {
        return BasicCompatibleChecker(pP.Packet, NetworkOpCodeEnum.ADD_PREFAB);
    }

    public AddNetworkGameObject() { }

    public AddNetworkGameObject(SaveObjectsManager sl, uint iI, GameObject goTS) {
        saveLoad = sl;
        gameObjectToSend = goTS;
        itemId = iI;
    }


    public override void SetValuesInPacket(SetValuesInPacketParams pP) {
        byte[] packet = pP.Packet.Skip(1).ToArray();
        itemId = (uint)ConvertToByteArray.ConvertBytesToValue(typeof(uint), packet, out int idBytesUsed);
        //Note sense clipped by skip basically gets the size of the prefab ID
        int bytesUsedAfterIdOfPrefab = Array.IndexOf(packet.Skip(idBytesUsed).ToArray(), (byte)0) + 1;
        prefabId = packet.Skip(idBytesUsed).Take(bytesUsedAfterIdOfPrefab - 1).ToArray();
        gameObjectPosX = (float)ConvertToByteArray.ConvertBytesToValue(typeof(float), packet.Skip(idBytesUsed + bytesUsedAfterIdOfPrefab).ToArray(), out int posBytesUsedX);
        gameObjectPosY = (float)ConvertToByteArray.ConvertBytesToValue(typeof(float), packet.Skip(idBytesUsed + bytesUsedAfterIdOfPrefab + posBytesUsedX).ToArray(), out int posBytesUsedY);
        gameObjectRotation = (float)ConvertToByteArray.ConvertBytesToValue(typeof(float), packet.Skip(idBytesUsed + bytesUsedAfterIdOfPrefab + posBytesUsedX + posBytesUsedY).ToArray(), out int rotBytesUsed);

                        //Dont need a plus one cuz packet already is plus 1 ahead
        specificBytes = packet.Skip(idBytesUsed + bytesUsedAfterIdOfPrefab + posBytesUsedX + posBytesUsedY + rotBytesUsed).ToArray();

        //Will return a negative value if it failed to get an amount of bytes we dont care tho just set it to zero
        int specificBytesUsed = Math.Max(0, pP.SaveLoad.GetAmountOfBytesUsedInPrefab(prefabId, specificBytes, true));

        ByteArrayPrint.PrintByteArray(specificBytes, "Specific bytes to be processed : ");
        Debug.Log($"IdBytes used : {idBytesUsed}, bytesUsedAsIdOfPrefab : {bytesUsedAfterIdOfPrefab},\nposBytesUsedX : {posBytesUsedX}, posBytesUsedY : {posBytesUsedY}\nrotBytesUsed : {rotBytesUsed}, AmountOfBytesUsed : {specificBytesUsed}");
        //ByteArrayPrint.PrintByteArray(prefabId, "Network Add Game object equals : ");

        BytesUsed = 1 + idBytesUsed + bytesUsedAfterIdOfPrefab + posBytesUsedX + posBytesUsedY + rotBytesUsed + specificBytesUsed;
        saveLoad = pP.SaveLoad;
    }

    public override bool IsTcp => true;

    public override byte[] GetPacketBytes() {
        List<byte> serializedData = saveLoad.PrefabGetByteArray(gameObjectToSend, true, true, true);
        byte[] uintByte = ConvertToByteArray.ConvertValueToBytes(itemId);
        return (new byte[1] { (byte)NetworkOpCodeEnum.ADD_PREFAB }).Concat(uintByte).Concat(serializedData).ToArray();
    }

    public override void ExecuteSentBytes() {
        GameObject newPrefab = SaveablePrefabManager.CreatePrefab(prefabId, new Vector2(gameObjectPosX, gameObjectPosY), gameObjectRotation, itemId);
        //Not totally accurate but gives us a good guestimate

        saveLoad.SetAllBytesInAPrefabSafe(newPrefab, prefabId, specificBytes, out int _, true);
    }
}
