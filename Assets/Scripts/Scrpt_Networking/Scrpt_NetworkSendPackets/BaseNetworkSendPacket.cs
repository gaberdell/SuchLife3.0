using UnityEngine;

//Sorry for high documentation kind of felt like this needed it though
//Have had multiple instances of me getting confused on what packets
//did what so this is the solution.

/// <summary>
/// Abstract Class <c>BaseNetworkSendPacket</c> is an abstract class
/// created to allow for easy processing of various game objects
/// in <c>ClientNetworkManager</c> and <c>ServerNetworkManager</c>
/// through the use of abstraction.
/// </summary>
public abstract class BaseNetworkSendPacket
{

    public virtual bool IsTcp { get; protected set; }

    public abstract int RequiredBytesToUse { get; protected set; }

    /// <summary>
    /// Bytes used when the constructor with bytes[] is called
    /// for processing a class in that constructor
    /// </summary>
    public int BytesUsed { get; protected set; } = -1;


    /// <summary>
    /// Classic C++ style big ol' setter func used to
    /// set all values while also allowing for unused ones
    /// to be properly discarded made to be easily used by
    /// a factory class
    /// </summary>
    /// <param name="pP">Packet parameters record</param>
    public abstract void SetValuesInPacket(SetValuesInPacketParams pP);

    /// <summary>
    /// Processes the given data from the child classes constructor
    /// and returns bytes based on it. 
    /// <example>
    /// <para>
    /// For example:
    /// </para>
    /// <code>
    /// private bool isFoo
    /// public ChildClass(bool iF) {
    ///     isFoo = iF;
    /// }
    /// public override byte[] GetPacketBytes() {
    ///     if (isFoo) {
    ///         return new byte[1]{1};
    ///     }
    ///     return new byte[1]{0};
    /// }
    /// </code>
    /// </example>
    /// </summary>
    /// <returns>The bytes nessecary to be sent to 
    /// client/server</returns>
    public abstract byte[] GetPacketBytes();

    /// <summary>
    /// Checks if the function is compatible if so returns it
    /// For example most bytes check for an op code will check if it has it
    /// alongside meeting length requirements
    /// 
    /// NOTE : Be careful when implementing only check if it matches length
    /// and other basic stuff as if lets say it points to something null or doesn't exsist
    /// yet is in the UDP and is still technically readible it will still take up space
    /// </summary>
    /// <returns>Is the current byte compatible and stuff</returns>
    public abstract bool IsCompatible(SetValuesInPacketParams pP);

    /// <summary>
    /// Execute the command associated with the network packet
    /// </summary>
    public abstract void ExecuteSentBytes();

    /// <summary>
    /// Processes bytes to preform some action on them delegated
    /// in a concrete child class
    /// </summary>
    /// <param name="sentBytes">Bytes sent from a udp/tcp 
    /// source that is potentially from a class such as this
    /// from the client/server</param>
    /// <returns>Returns true if the given bytes were
    /// intended to be processed by this false if not.</returns>
    //public abstract bool ProcessSentBytes(byte[] sentBytes);


    protected bool BasicCompatibleChecker(byte[] bytesToCheck, NetworkOpCodeEnum opCodeToCheckAgainst) {
        if (bytesToCheck.Length >= RequiredBytesToUse) {
            return bytesToCheck[0] == (byte)opCodeToCheckAgainst;
        }
        return false;
    }
}
