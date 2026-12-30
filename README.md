# Animal Company 0.11

This doesn't come with a backend, you'll have to make your own. The API scripts are in `Scripts/AnimalCompany/AnimalCompany/API`, and you can change the backend URL in `AnimalCompanyAPI.cs`

The game uses Fusion 2, so make sure to change the App IDs in `PhotonAppSettings`. Don't use Photon Realtime or PUN, they won't work

I'm pretty sure you need to have the app on a applab dont matter if public or private to test it on VR

I also switched the lighting over to Bakery because Unity's built-in lighting just wouldn't bake bcuz its a gaybo. You'll need your own copy of Bakery if you want to rebake the lighting

The occlusion culling data isn't included, so you'll have to bake it yourself. Open the scene, go to `Window > Rendering > Occlusion Culling`, click the `Bake` tab, then hit `Bake`

also yes this readme is a bit of ai bcuz im lazy lmao
