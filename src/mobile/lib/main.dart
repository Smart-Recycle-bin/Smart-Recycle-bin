import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:shared_preferences/shared_preferences.dart';

// Core
import 'core/config/app_config.dart';
import 'core/network/api_client.dart';
import 'core/notifications/device_token_remote_data_source.dart';
import 'core/notifications/fcm_service.dart';
import 'core/storage/token_storage.dart';
import 'core/theme/app_theme.dart';

// Auth Feature
import 'features/auth/data/datasources/auth_remote_data_source.dart';
import 'features/auth/data/models/user_model.dart';
import 'features/auth/data/repositories/auth_repository_impl.dart';
import 'features/auth/presentation/viewmodels/auth_viewmodel.dart';
import 'features/auth/presentation/views/login_view.dart';

// Collector Bins Feature
import 'features/collector_bins/data/datasources/collector_bins_remote_data_source.dart';
import 'features/collector_bins/data/repositories/collector_bins_repository_impl.dart';
import 'features/collector_bins/presentation/viewmodels/collector_bins_viewmodel.dart';

// Notifications Feature
import 'features/notifications/data/datasources/notifications_remote_data_source.dart';
import 'features/notifications/data/repositories/notifications_repository_impl.dart';
import 'features/notifications/presentation/viewmodels/notifications_viewmodel.dart';

// Map & Bins Feature
import 'features/map_bins/data/datasources/bins_remote_data_source.dart';
import 'features/map_bins/data/repositories/bins_repository_impl.dart';
import 'features/map_bins/presentation/viewmodels/map_bins_viewmodel.dart';

// Scan & Active Session Feature
import 'features/scan_session/data/datasources/session_remote_data_source.dart';
import 'features/scan_session/data/repositories/session_repository_impl.dart';
import 'features/scan_session/presentation/viewmodels/active_session_viewmodel.dart';

// Survey Feature
import 'features/survey/data/datasources/survey_remote_data_source.dart';
import 'features/survey/data/repositories/survey_repository_impl.dart';
import 'features/survey/presentation/viewmodels/surveys_list_viewmodel.dart';
import 'features/survey/presentation/viewmodels/verify_survey_viewmodel.dart';

// Marketplace Feature
import 'features/marketplace/data/datasources/marketplace_remote_data_source.dart';
import 'features/marketplace/data/repositories/marketplace_repository_impl.dart';
import 'features/marketplace/presentation/viewmodels/marketplace_viewmodel.dart';

// Wallet Feature
import 'features/wallet/data/datasources/wallet_remote_data_source.dart';
import 'features/wallet/data/repositories/wallet_repository_impl.dart';
import 'features/wallet/presentation/viewmodels/wallet_viewmodel.dart';

// Profile Feature
import 'features/profile/data/datasources/profile_remote_data_source.dart';
import 'features/profile/data/repositories/profile_repository_impl.dart';
import 'features/profile/presentation/viewmodels/profile_viewmodel.dart';

// Shell
import 'features/shell/presentation/views/collector_shell_view.dart';
import 'features/shell/presentation/views/main_shell_view.dart';

//firebase
import 'package:firebase_core/firebase_core.dart';
import 'package:firebase_messaging/firebase_messaging.dart';

import 'firebase_options.dart';

@pragma('vm:entry-point')
Future<void> firebaseMessagingBackgroundHandler(
    RemoteMessage message) async {
  await Firebase.initializeApp(
    options: DefaultFirebaseOptions.currentPlatform,
  );

  debugPrint('Background message received: ${message.messageId}');
}

void main() async {
  WidgetsFlutterBinding.ensureInitialized();

  // Initialize Firebase
  await Firebase.initializeApp(
    options: DefaultFirebaseOptions.currentPlatform,
  );

  // Register background message handler
  FirebaseMessaging.onBackgroundMessage(
    firebaseMessagingBackgroundHandler,
  );

  // Request notification permission
  final messaging = FirebaseMessaging.instance;

  final settings = await messaging.requestPermission(
    alert: true,
    badge: true,
    sound: true,
  );

  debugPrint(
    'Notification permission: ${settings.authorizationStatus}',
  );

  // Get FCM Token
  final fcmToken = await messaging.getToken();

  debugPrint(
    'FCM Token obtained: ${fcmToken != null}',
  );

  final sharedPrefs = await SharedPreferences.getInstance();
  final tokenStorage = TokenStorage(sharedPrefs);
  final navigatorKey = GlobalKey<NavigatorState>();
  final messengerKey = GlobalKey<ScaffoldMessengerState>();
  final apiClient = ApiClient(
    tokenStorage: tokenStorage,
    baseUrl: AppConfig.apiBaseUrl,
  );

  final fcmService = FcmService(
    remoteDataSource: DeviceTokenRemoteDataSourceImpl(apiClient: apiClient),
    tokenStorage: tokenStorage,
  );
  await fcmService.init();

  final notificationsRepository = NotificationsRepositoryImpl(
    remoteDataSource: NotificationsRemoteDataSourceImpl(apiClient: apiClient),
  );
  final notificationsViewModel = NotificationsViewModel(
    notificationsRepository: notificationsRepository,
  );
  fcmService.onNotificationReceived = () {
    notificationsViewModel.fetchUnreadCount();
  };

  final collectorBinsRepository = CollectorBinsRepositoryImpl(
    remoteDataSource: CollectorBinsRemoteDataSourceImpl(apiClient: apiClient),
  );
  final collectorBinsViewModel = CollectorBinsViewModel(
    collectorBinsRepository: collectorBinsRepository,
  );

  final authRepository = AuthRepositoryImpl(
    remoteDataSource: AuthRemoteDataSourceImpl(apiClient: apiClient),
    tokenStorage: tokenStorage,
    fcmService: fcmService,
  );
  final authViewModel = AuthViewModel(authRepository: authRepository)..init();

  apiClient.onSessionExpired = () {
    collectorBinsViewModel.clear();
    notificationsViewModel.clear();
    authViewModel.handleSessionExpired();
    navigatorKey.currentState?.pushAndRemoveUntil(
      MaterialPageRoute(builder: (_) => const LoginView()),
      (route) => false,
    );
    messengerKey.currentState
      ?..hideCurrentSnackBar()
      ..showSnackBar(
        const SnackBar(
          content: Text('Session expired. Please sign in again.'),
        ),
      );
  };

  final binsRepository = BinsRepositoryImpl(
    remoteDataSource: BinsRemoteDataSourceImpl(apiClient: apiClient),
  );

  final sessionRepository = SessionRepositoryImpl(
    remoteDataSource: SessionRemoteDataSourceImpl(apiClient: apiClient),
  );

  final surveyRepository = SurveyRepositoryImpl(
    remoteDataSource: SurveyRemoteDataSourceImpl(apiClient: apiClient),
  );

  final marketplaceRepository = MarketplaceRepositoryImpl(
    remoteDataSource: MarketplaceRemoteDataSourceImpl(apiClient: apiClient),
  );

  final walletRepository = WalletRepositoryImpl(
    remoteDataSource: WalletRemoteDataSourceImpl(apiClient: apiClient),
  );

  final profileRepository = ProfileRepositoryImpl(
    remoteDataSource: ProfileRemoteDataSourceImpl(apiClient: apiClient),
  );
  final savedUser = tokenStorage.getUserData();
  final isCollector = savedUser != null && UserModel.fromJson(savedUser).isCollector;

  runApp(
    MultiProvider(
      providers: [
        ChangeNotifierProvider<AuthViewModel>.value(value: authViewModel),
        ChangeNotifierProvider<NotificationsViewModel>.value(
          value: notificationsViewModel,
        ),
        ChangeNotifierProvider<CollectorBinsViewModel>.value(
          value: collectorBinsViewModel,
        ),
        ChangeNotifierProvider(
          create: (_) => MapBinsViewModel(binsRepository: binsRepository),
        ),
        ChangeNotifierProvider(
          create: (_) => ActiveSessionViewModel(sessionRepository: sessionRepository),
        ),
        ChangeNotifierProvider(
          create: (_) => SurveysListViewModel(surveyRepository: surveyRepository),
        ),
        ChangeNotifierProvider(
          create: (_) => VerifySurveyViewModel(surveyRepository: surveyRepository),
        ),
        ChangeNotifierProvider(
          create: (_) => MarketplaceViewModel(
            marketplaceRepository: marketplaceRepository,
            walletRepository: walletRepository,
          ),
        ),
        ChangeNotifierProvider(
          create: (_) => WalletViewModel(walletRepository: walletRepository),
        ),
        ChangeNotifierProvider(
          create: (_) => ProfileViewModel(profileRepository: profileRepository),
        ),
      ],
      child: EcoBinApp(
        isAuthenticated: tokenStorage.isAuthenticated,
        isCollector: isCollector,
        navigatorKey: navigatorKey,
        messengerKey: messengerKey,
      ),
    ),
  );
}

class EcoBinApp extends StatelessWidget {
  final bool isAuthenticated;
  final bool isCollector;
  final GlobalKey<NavigatorState>? navigatorKey;
  final GlobalKey<ScaffoldMessengerState>? messengerKey;

  const EcoBinApp({
    super.key,
    required this.isAuthenticated,
    this.isCollector = false,
    this.navigatorKey,
    this.messengerKey,
  });

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'EcoBin',
      navigatorKey: navigatorKey,
      scaffoldMessengerKey: messengerKey,
      debugShowCheckedModeBanner: false,
      theme: AppTheme.lightTheme,
      home: isAuthenticated
          ? (isCollector ? const CollectorShellView() : const MainShellView())
          : const LoginView(),
    );
  }
}
