using System;
using System.Linq;
using System.Net.Sockets;
using UnityEngine;
using UnityEngine.XR;

/*
Sent from Server to Clients
TCP : Add our player to the scene
 0      7 8     15 16    23 24    31 32    39 40    47 48    55 56    63
+--------+
|ENUM_PLR|
+--------+--------+--------+--------+--------+--------+--------+--------+
|             NETWORK_ID            |        PLAYER_POS_X_FLOAT         |
+--------+--------+--------+--------+--------+--------+--------+--------+
|        PLAYER_POS_Y_FLOAT         |        PLAYER_ROT_Z_FLOAT         |
+--------+--------+--------+--------+--------+--------+--------+--------+
*/

public class AddPlayerFromNetwork : BaseNetworkSendPacket {
    //Vars used by both
    private uint itemId;
    private float gameObjectPosX;
    private float gameObjectPosY;
    private float gameObjectRotation;

    //Vars needed by sender

    //Vars needed by reciever
    private InitialWorldSetup initWorldSetup;

    public override int RequiredBytesToUse { get; protected set; } = 17;

    public override bool IsCompatible(SetValuesInPacketParams pP) {
        return BasicCompatibleChecker(pP.Packet, NetworkOpCodeEnum.ADD_LOCAL_PLAYER);
    }

    public AddPlayerFromNetwork() { }

    public AddPlayerFromNetwork(uint iI, Vector2 goPos, float rot) {
        itemId = iI;
        gameObjectPosX = goPos.x;
        gameObjectPosY = goPos.y;
        gameObjectRotation = rot;
    }

    public override void SetValuesInPacket(SetValuesInPacketParams pP) {
        byte[] bytes = pP.Packet.Skip(1).ToArray();
        ByteArrayPrint.PrintByteArray(bytes, "Printing bytes from network saying its us : ");
        initWorldSetup = pP.InitWorldSetup;
        itemId = (uint)ConvertToByteArray.ConvertBytesToValue(typeof(uint), bytes, out int idBytesUsed);
        gameObjectPosX = (float)ConvertToByteArray.ConvertBytesToValue(typeof(float), bytes.Skip(idBytesUsed).ToArray(), out int posBytesUsedX);
        gameObjectPosY = (float)ConvertToByteArray.ConvertBytesToValue(typeof(float), bytes.Skip(idBytesUsed + posBytesUsedX).ToArray(), out int posBytesUsedY);
        gameObjectRotation = (float)ConvertToByteArray.ConvertBytesToValue(typeof(float), bytes.Skip(idBytesUsed + posBytesUsedX + posBytesUsedY).ToArray(), out int rotBytesUsed);
        BytesUsed = 1 + idBytesUsed + posBytesUsedX + posBytesUsedY + rotBytesUsed;
    }

    public override bool IsTcp => true;

    public override byte[] GetPacketBytes() {
        byte[] uintByte = ConvertToByteArray.ConvertValueToBytes(itemId);
        byte[] gameObjectPosXByte = ConvertToByteArray.ConvertValueToBytes(gameObjectPosX);
        byte[] gameObjectPosYByte = ConvertToByteArray.ConvertValueToBytes(gameObjectPosY);
        byte[] gameObjectRotationByte = ConvertToByteArray.ConvertValueToBytes(gameObjectRotation);
        return (new byte[1] {(byte)NetworkOpCodeEnum.ADD_LOCAL_PLAYER}).Concat(uintByte)
                .Concat(gameObjectPosXByte).Concat(gameObjectPosYByte)
                .Concat(gameObjectRotationByte).ToArray();
    }

    public override void ExecuteSentBytes() {
        GameObject player = SaveablePrefabManager.CreatePrefab("Player", new Vector2(gameObjectPosX, gameObjectPosY), gameObjectRotation, itemId);
        initWorldSetup.AddPlayerToGame(player);
    }
}
