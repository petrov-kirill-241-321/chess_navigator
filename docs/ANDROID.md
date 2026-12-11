# Шахматный навигатор для Android

Мобильный клиент использует то же ядро, что Windows и CLI. Это отдельное нативное приложение на C# и .NET for Android, без WPF, сервера и браузера. Интерфейс рассчитан на сенсорное управление: список партий и экран просмотра открываются отдельно.

## Где находится код

| Файл | Назначение |
|---|---|
| [ChessNavigator.Android.csproj](../src/ChessNavigator.Android/ChessNavigator.Android.csproj) | Проект `net10.0-android`, минимальная версия Android 7.0 (API 24), APK для ARM64 и x86-64. Ссылается на те же Core и Infrastructure. |
| [MainActivity.cs](../src/ChessNavigator.Android/MainActivity.cs) | Библиотека и поиск, навигация пальцем, выбор файла системным диалогом. |
| [BoardView.cs](../src/ChessNavigator.Android/BoardView.cs) | Рисует доску и фигуры векторными контурами через Android Canvas; подсвечивает последний ход. |
| [MobileLibrary.cs](../src/ChessNavigator.Android/MobileLibrary.cs) | Подключает три встроенные партии и передаёт выбранный файл из Android в общий `PgnLibrary`. |
| [AndroidManifest.xml](../src/ChessNavigator.Android/Properties/AndroidManifest.xml) | Метаданные устанавливаемого приложения. |

Импортированные PGN сохраняются в приватном хранилище приложения. Перезапуск не очищает библиотеку. Она отдельная от Windows, не синхронизируется по сети и удаляется при удалении приложения или его данных. Проект собирается отдельно от основного решения, чтобы для сборки WPF и CLI не требовалась Android-нагрузка.

## Подготовка SDK и выпуск APK

Понадобятся .NET SDK из [global.json](../global.json), нагрузка .NET for Android, Android SDK и JDK. Для Android SDK и JDK удобно использовать короткие пути с латиницей. Команды для PowerShell из корня проекта:

```powershell
dotnet workload install android
dotnet build src/ChessNavigator.Android -t:InstallAndroidDependencies -f net10.0-android "-p:AndroidSdkDirectory=C:/Android/sdk" "-p:JavaSdkDirectory=C:/Android/jdk" -p:AcceptAndroidSDKLicenses=True
./scripts/publish-android.ps1 -AndroidSdkDirectory C:/Android/sdk -JavaSdkDirectory C:/Android/jdk
```

Параметр `AcceptAndroidSDKLicenses=True` принимает лицензии Android SDK; используйте его, если согласны с ними. Описание параметров — в [документации Microsoft](https://learn.microsoft.com/dotnet/android/getting-started/installation/dependencies). При успешной сборке скрипт кладёт подписанный APK для локальной установки в `artifacts/publish/android/ChessNavigator.apk`. Это не пакет для публикации в Google Play.

**Готовая сборка:** [ChessNavigator.apk](../artifacts/publish/android/ChessNavigator.apk) (около 7,2 МиБ). Проверены подпись APK (v2/v3), идентификатор `org.chessnavigator.app`, минимальная версия Android 7.0 (API 24), обе архитектуры и наличие двух встроенных PGN с тремя партиями. ADB не обнаружил подключённого телефона или эмулятора, поэтому запуск на Android отдельно не проверен. Сборка предназначена для локальной установки; это не выпуск в Google Play.

Если папка проекта содержит кириллицу, скрипт публикации использует временную свободную букву диска для AAPT2. Переименовывать или переносить проект не нужно.

## Как показать на Android

**На телефоне.** Передайте APK на устройство ARM64 с Android 7 или новее. Откройте его через приложение «Файлы» и установите. Если Android запросит разрешение на установку из этого источника, выдайте его для выбранного файлового приложения. Значок называется **Шахматный навигатор**.

**На компьютере.** Создайте и запустите виртуальное устройство x86-64 в Android Studio → Device Manager. Перетащите APK на окно эмулятора или установите его через ADB:

```powershell
adb devices
adb install -r artifacts/publish/android/ChessNavigator.apk
adb shell am start -n org.chessnavigator.app/.MainActivity
```

Для телефона через ADB предварительно включите USB-отладку. На защите можно открыть окно эмулятора на проекторе или показать экран подключённого телефона через Android Studio.

### Сценарий показа

1. Откройте приложение. Найдите Фишера или Синдарова через поиск в библиотеке.
2. Откройте шестую партию Фишера — Спасского. Нажмите последнюю кнопку перемотки: должен появиться полуход 81 из 81 и подсветка `e4 → f4`.
3. Перейдите к произвольной позиции ползунком или нажатием на ход. Разверните доску кнопкой ↻.
4. Вернитесь в библиотеку, нажмите **Добавить PGN** и выберите [учебный файл](../samples/tz_examples.pgn), заранее скопированный на устройство. Закройте приложение и откройте его снова: импортированные партии должны остаться в списке.
