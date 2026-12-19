using System;
using System.Linq;
using System.Threading;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;
using Windows.Storage.Streams;
using Windows.Foundation;

sealed class Providers : ITransport {
    readonly Hid hid=new Hid();
    static T Await<T>(IAsyncOperation<T> op,CancellationToken cancel){
        try{
            while(op.Status==AsyncStatus.Started){
                if(cancel.WaitHandle.WaitOne(50)){op.Cancel();cancel.ThrowIfCancellationRequested();}
            }
            return op.GetResults();
        }finally{if(op.Status!=AsyncStatus.Started)op.Close();}
    }
    public static List<Endpoint> Services(){
        var ports=new List<Endpoint>();
        using(var limit=new CancellationTokenSource(5000)){
            var selector=GattDeviceService.GetDeviceSelectorFromUuid(GattServiceUuids.Battery);
            var items=Await(DeviceInformation.FindAllAsync(selector),limit.Token);
            foreach(var item in items){
                if(!item.IsEnabled)continue;
                using(var hash=SHA256.Create()){
                    string id=BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(item.Id)),0,8).Replace("-","");
                    ports.Add(new Endpoint{Ble=true,Id=id,Path=item.Id});
                }
            }
        }
        return ports;
    }
    public Sample Query(Endpoint port,CancellationToken cancel){
        if(!port.Ble)return hid.Query(port,cancel);
        using(var limit=CancellationTokenSource.CreateLinkedTokenSource(cancel)){
            limit.CancelAfter(5000);
            using(var service=Await(GattDeviceService.FromIdAsync(port.Path),limit.Token)){
                if(service==null||service.Uuid!=GattServiceUuids.Battery)throw new Exception("BLE service");
                using(var device=Await(BluetoothLEDevice.FromIdAsync(service.Session.DeviceId.Id),limit.Token))
                if(device==null||device.ConnectionStatus!=BluetoothConnectionStatus.Connected||!device.DeviceInformation.Pairing.IsPaired)
                    throw new Exception("BLE offline");
                var result=Await(service.GetCharacteristicsForUuidAsync(GattCharacteristicUuids.BatteryLevel),limit.Token);
                if(result.Status!=GattCommunicationStatus.Success||result.Characteristics.Count!=1)throw new Exception("BLE service");
                var value=Await(result.Characteristics[0].ReadValueAsync(BluetoothCacheMode.Uncached),limit.Token);
                if(value.Status!=GattCommunicationStatus.Success||value.Value.Length!=1)throw new Exception("BLE read");
                using(var reader=DataReader.FromBuffer(value.Value)){
                    int n=reader.ReadByte();
                    if(n>100)throw new Exception("BLE range");
                    return new Sample{Percent=n};
                }
            }
        }
    }
}
