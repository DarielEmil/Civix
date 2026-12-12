# Civix-App

Civix-App en Xamarin.Forms 5.0.0.2662. `Civix-App.sln` contiene la app compartida y los proyectos Android e iOS. Las seis pantallas se renderizan con controles de Xamarin.Forms y se pueden usar sin conexión.

Las vistas XAML y su código C# están en [`Civix-App/Pages/`](Civix-App/Pages/). El tema de la app se edita en [`Civix-App/Ui/CivixAppTheme.xaml`](Civix-App/Ui/CivixAppTheme.xaml).

## Android

Requiere Mono 6.12 con MSBuild, Xamarin.Android 13.2.2, JDK 11 o 17 y Android SDK con las plataformas 33 y 34, Build Tools 34.0.0 y Platform Tools.

Desde la raíz del proyecto, con el SDK y Java configurados:

```sh
msbuild Civix-App.Android/Civix-App.Android.csproj -restore -t:SignAndroidPackage
```

En esta Mac, el entorno de Android está en `~/.local/share/xamarin-legacy`. Usa `~/.local/share/xamarin-legacy/msbuild` en lugar de `msbuild` y `~/.local/share/xamarin-legacy/android-sdk/platform-tools/adb` en lugar de `adb` en los comandos. Para iniciar el emulador local, lista los AVD disponibles y selecciona uno por su nombre:

```sh
xamarin_dir="$HOME/.local/share/xamarin-legacy"
export ANDROID_HOME="$xamarin_dir/android-sdk"
export ANDROID_AVD_HOME="$xamarin_dir/avd"
"$ANDROID_HOME/emulator/emulator" -list-avds
"$ANDROID_HOME/emulator/emulator" -avd "<nombre-del-avd>"
```

El APK de depuración firmado queda en `Civix-App.Android/bin/Debug/`. Con un emulador encendido o un dispositivo conectado, instálalo y abre la app:

```sh
adb install -r Civix-App.Android/bin/Debug/com.example.civixapp-Signed.apk
activity=$(adb shell cmd package resolve-activity --brief \
  -a android.intent.action.MAIN -c android.intent.category.LAUNCHER -p com.example.civixapp | tail -n 1)
adb shell am start -n "$activity"
```

El código C# usa las APIs enlazadas de Android 33 y el manifiesto apunta a Android 34. Xamarin.Android 13.2.2 admite esa combinación; puede emitir la advertencia `XA1008`.

## iOS

Requiere Mono con MSBuild, Xamarin.iOS 16 y una instalación compatible de Xcode 15 con un simulador de iOS. Para compilar la app del simulador:

```sh
msbuild Civix-App.sln -restore -p:Configuration=Debug -p:Platform=iPhoneSimulator
```

Microsoft finalizó el soporte de Xamarin el 1 de mayo de 2024.
