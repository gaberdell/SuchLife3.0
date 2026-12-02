using System;
using System.Linq;
using UnityEngine;
using UnityEngine.XR;
using Object = UnityEngine.Object;

/*
Sent from Client to Server
TCP : Send over player UUID to let it know player is joining
 0      7 8     15 16    23 24    31 32    39 40    47 48    55 56    63
+--------+
|ENUM_DWT|
+--------+--------+--------+--------+--------+--------+--------+--------+
+                                                                       +
|                                                                       |
+                              PLAYER_GUID                              +
|                                                                       |
+--------+--------+--------+--------+--------+--------+--------+--------+
|                       STRING_FOR_PLAYER_USER_NAME                      
+--------+--------+--------+--------+--------+--------+--------+. .  .   
|   00   |
+--------+
*/

public class PlayerAddPacket : BaseNetworkSendPacket {
    private Guid playerGUID;
    private string playerUsername;

    private int playerClientID;

    private SaveObjectsManager saveLoad;

    public override int RequiredBytesToUse { get; protected set; } = 19;

    public override bool IsCompatible(SetValuesInPacketParams pP) {
        return BasicCompatibleChecker(pP.Packet, NetworkOpCodeEnum.DEAL_WITH_TCP_CONNECTION);
    }

    public PlayerAddPacket() { }

    public PlayerAddPacket(Guid plrGUID, string userName) {
        playerGUID = plrGUID;
        playerUsername = userName;
    }

    public override void SetValuesInPacket(SetValuesInPacketParams pP) {
        byte[] plrBytes = pP.Packet.Skip(1).ToArray();
        playerGUID = (Guid)ConvertToByteArray.ConvertBytesToValue(typeof(Guid), plrBytes, out int bytesUsed);
        playerUsername = (string)ConvertToByteArray.ConvertBytesToValue(typeof(string), 
                                                        plrBytes.Skip(bytesUsed).ToArray(), out int stringLen);
        BytesUsed = 1 + bytesUsed + stringLen;

        saveLoad = pP.SaveLoad;
        playerClientID = pP.PlayerClientID;
    }

    public override bool IsTcp => true;

    public override byte[] GetPacketBytes() {
        Debug.Log("Player sent packet sent over");
        byte[] serializedData = ConvertToByteArray.ConvertValueToBytes(playerGUID);
        byte[] plrByteUsername = ConvertToByteArray.ConvertValueToBytes(playerUsername);
        return (new byte[1] { (byte)NetworkOpCodeEnum.DEAL_WITH_TCP_CONNECTION }).Concat(serializedData).Concat(plrByteUsername).ToArray();
    }

    //A lot of jank to work around not being able to grab stuff directly
    public override void ExecuteSentBytes() {
        //Send over added gameobjects to new player
        bool isPlayerAlreadyInGame = false;
        foreach (GameObject saveObject in SaveablePrefabManager.SaveablePrefabs) {
            Debug.Log($"Sending prefab named over {saveObject.name}");
            BaseNetworkSendPacket packetToSend = null;

            PlayerGUIDInfo isOurPlayer = saveObject.GetComponent<PlayerGUIDInfo>();
            PrefabSaveInfo saveInfo = saveObject.GetComponent<PrefabSaveInfo>();
            if (isOurPlayer != null && isOurPlayer.PlayerGUID == playerGUID) {
                isPlayerAlreadyInGame = true;

                packetToSend = new AddPlayerFromNetwork(saveInfo.NetworkId,
                    saveObject.transform.position, saveObject.transform.eulerAngles.z);

                //Tell server our player info
                ServerNetworkManager.AddPlayer(playerGUID, saveObject);
                ServerNetworkManager.AddClientIDToPlayer(playerClientID, saveObject.GetComponent<PlayerNetworkDataToMovement>());
            }
            else {
                packetToSend = new AddNetworkGameObject(saveLoad, saveInfo.NetworkId, saveObject);
            }
            ServerNetworkManager.SendToTcp(playerClientID, packetToSend.GetPacketBytes());
        }

        if (isPlayerAlreadyInGame) {
            Debug.Log("Exiting Early due to player already exsisting");
            return;
        }
        
        GameObject newPlayer = SaveablePrefabManager.CreatePrefab("ServerPlayer", Vector3.zero, 0f, null, true);
        ServerNetworkManager.AddPlayer(playerGUID, newPlayer);
        ServerNetworkManager.AddClientIDToPlayer(playerClientID, newPlayer.GetComponent<PlayerNetworkDataToMovement>());
        PlayerGUIDInfo playerInfo = newPlayer.GetComponent<PlayerGUIDInfo>();
        playerInfo.PlayerGUID = playerGUID;
        playerInfo.PlayerUsername = playerUsername;
        PrefabSaveInfo prefabSaveInfo = newPlayer.GetComponent<PrefabSaveInfo>();

        foreach (var clientPair in ServerNetworkManager.GetTcpClientData()) {
            BaseNetworkSendPacket packetToSendOver;
            if (clientPair.Key == playerClientID) {
                packetToSendOver = new AddPlayerFromNetwork(prefabSaveInfo.NetworkId, Vector3.zero, 0f);
            }
            else {
                packetToSendOver = new AddNetworkGameObject(saveLoad, prefabSaveInfo.NetworkId, newPlayer);
            }
            ServerNetworkManager.SendToTcp(clientPair.Key, packetToSendOver.GetPacketBytes());
        }
    }
}
