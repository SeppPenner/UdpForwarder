## Basic usage

### Binaries
The self contained archives for Windows and Linux are attached to each
[release](https://github.com/SeppPenner/UdpForwarder/releases). Up to version 1.0.2 they were
framework dependent and were committed to the `Published` folder of this repository, the archives of
those versions are still reachable through the tags `1.0.0` to `1.0.2`.

### JSON configuration (Adjust this to your needs)
```json
{
    "AllowedHosts": "*",
    "UdpForwarderService": {
        "ServiceDelayInMilliSeconds": 30000,
        "HeartbeatIntervalInMilliSeconds": 30000,
        "ListenPort": 1700,
        "ForwardPort": 1800,
        "ForwardHost": "192.168.2.205",
        "TimeoutSeconds": 30
    }
}
```
