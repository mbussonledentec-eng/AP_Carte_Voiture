# Matrice de traçabilité

**Version 1.0.0.** Exigence → cas d'utilisation (UC, voir dossier de conception §2) → composant / classe → test → preuve.
*Légende des preuves* : **A** = test automatisé xUnit (`APCommun.Tests`, 120 méthodes `Fact`/`Theory`) ; **R** = recette manuelle (`07-plan-tests-et-recette.md`, REC01–REC15 et contrôles CT01–CT12) ; **I** = inspection du code ou de la configuration.
Les noms de tests sont ceux des méthodes ; `Classe.Méthode`. **Aucune exigence Must n'est sans preuve** ; les exigences qui ne se prouvent pas par un test automatisé (interface, performance, accessibilité) sont reliées à une recette manuelle précise.
*Honnêteté de lecture* : au moment de la rédaction, les tests n'ont pas pu être exécutés (pas de SDK) : la colonne « Statut » du rapport d'exécution est à renseigner après la première exécution (`07`, § Rapport d'exécution).

## 1. Exigences fonctionnelles

| Exigence | P | UC | Composant / classe | Tests et preuves |
|---|---|---|---|---|
| EF001 Connexion | Must | UC1 | `LoginViewModel`, `AuthService`, `LoginPage` | A `LoginViewModelTests.Successful_login_opens_the_main_screens_and_clears_the_password`, `Rejected_credentials_give_one_generic_message…`, `Missing_fields_show_an_error…` ; R REC01 |
| EF002 Jetons en stockage sécurisé | Must | UC1 | `SessionManager`, `MauiSecureStore` | A `SessionAndConfigurationTests.Tokens_are_written_only_to_the_secure_store`, `ApiClientTests.Logs_never_contain_tokens_or_passwords` ; I `AndroidManifest` (`allowBackup=false`), aucune écriture `Preferences` (recherche dans le code) |
| EF003 Renouvellement / redirection | Must | UC1 | `ApiClient.RefreshCoreAsync`, `SessionCoordinator` | A `ApiClientTests.Unauthorized_triggers_exactly_one_refresh…`, `Failed_refresh_ends_the_session_without_looping`, `Second_unauthorized_after_a_successful_refresh…`, `Concurrent_unauthorized_responses_share_a_single_refresh`, `SessionCoordinatorTests.Session_expiry_stops_realtime_returns_to_login_and_informs_the_user`, `SessionAndConfigurationTests.Session_is_restored_from_the_secure_store_at_startup` ; R REC01, REC15 |
| EF004 Déconnexion + nettoyage | Must | UC1 | `SessionManager.ClearAsync`, `ShellNavigationService.SwitchToLoginAsync` | A `SessionAndConfigurationTests.Logout_removes_tokens_clears_the_private_cache_and_notifies_once`, `Cache_is_isolated_per_account`, `SessionCoordinatorTests.Voluntary_logout_returns_to_login…` ; R CT03 (retour arrière) |
| EF010 Liste (image, nom, rareté, cours) | Must | UC2 | `CatalogViewModel`, `CardItemViewModel`, `CatalogPage` | A `CatalogViewModelTests.Loading_the_catalog_shows_the_cards_in_the_content_state` ; R REC02, CT05 (tailles d'écran) |
| EF011 Recherche temporisée | Must | UC3 | `CatalogViewModel.ScheduleReload` | A `CatalogViewModelTests.Search_is_debounced_and_sent_to_the_server` |
| EF012 Filtres marque/modèle/rareté | Must | UC3 | `CatalogViewModel` (chips, `ClearFiltersCommand`) | A `CatalogFiltersTests.Active_filters_are_visible_combinable_and_resettable`, `Filters_are_sent_to_the_server_as_query_parameters` ; R REC02 |
| EF013 Tri | Should | UC3 | `CatalogViewModel.SortOptions` | I code ; R REC02 |
| EF014 Pagination sans doublon, reprise | Must | UC2 | `CatalogViewModel.LoadMoreAsync` | A `CatalogFiltersTests.Pagination_appends_pages_without_duplicates…`, `Failed_page_load_keeps_the_list_and_allows_a_retry…` |
| EF015 État vide adapté | Should | UC3 | `StateOverlay`, `ClearFiltersCommand` | A `CatalogViewModelTests.Empty_result_shows_the_empty_state`, `CatalogFiltersTests.Clearing_filters_from_the_empty_state_reloads_the_list` |
| EF020 Données de la fiche, champs absents | Must | UC4 | `CardDetailViewModel.ApplyCard`, `CardDetailPage` | A `ErrorFormattingAndMappingTests.Card_with_missing_optional_fields_is_still_displayable`, `CardDetailViewModelTests.Loading_shows_the_card_with_its_price` ; R REC02 |
| EF021 Cours, variation, heure en direct | Must | UC4 | `CardItemViewModel.ApplyQuote`, `SignalRRealtimeClient` | A `CardDetailViewModelTests.Quote_for_this_card_updates_the_price…`, `Late_quote_does_not_overwrite_a_newer_one`, `CatalogViewModelTests.Realtime_quote_updates_the_matching_card…` ; R REC03 |
| EF022 Historique de cours | Should | UC4 | `PriceChartDrawable`, `CardDetailViewModel.HistoryPoints` | I code ; R CT07 |
| EF023 Péremption / flux interrompu | Must | UC4 | `ViewModelBase.RealtimeState`, `CardItemViewModel.IsStale`, `ScreenChrome` | A `CardDetailViewModelTests.Lost_stream_marks_the_price_as_last_known_value_not_live`, `CatalogViewModelTests.Prices_are_flagged_stale_when_the_stream_is_lost…` ; R REC04 |
| EF024 Offres et statuts | Must | UC4 | `OfferItemViewModel`, `CardDetailViewModel.OnOffer` | A `CardDetailViewModelTests.Offer_event_triggers_a_reference_reload_of_the_offers`, `MarketActionsTests.Owner_can_edit_and_withdraw_but_a_buyer_cannot` |
| EF030 Achat avec récapitulatif | Must | UC6 | `CardDetailViewModel.BuyAsync`, `MarketService` | A `CardDetailViewModelTests.Buy_requires_confirmation_and_declining_sends_nothing`, `Successful_purchase_is_announced_only_with_a_final_positive_status_and_transaction_id` ; R REC05 |
| EF031 Créer une offre | Must | UC8 | `CardDetailViewModel.SellAsync` | A `MarketActionsTests.Sell_creates_an_offer_with_a_validated_price_after_confirmation`, `Sell_with_an_invalid_price_sends_nothing`, `A_copy_already_engaged_cannot_be_sold…` |
| EF032 Modifier / retirer | Must | UC8 | `EditOfferAsync`, `WithdrawOfferAsync`, `OfferItemViewModel.CanEdit/CanWithdraw` | A `MarketActionsTests.Owner_can_edit_and_withdraw…`, `Withdrawing_an_offer_requires_confirmation`, `Editing_an_offer_with_an_invalid_price_sends_nothing` |
| EF033 Réserver, expiration visible | Must | UC7 | `ReserveAsync`, `OfferItemViewModel.Tick`, `ITicker` | A `MarketActionsTests.Reserving_sends_one_request…`, `Active_reservation_shows_remaining_time_and_counts_down_each_tick` ; R REC08 |
| EF034 Annuler une réservation | Should | UC7 | `CancelReservationAsync` | I code ; R CT08 |
| EF035 Anti double soumission + idempotence | Must | UC6–UC10 | `RunExclusiveAsync`, commandes asynchrones, `IdempotencyKeys` | A `CardDetailViewModelTests.Double_tap_on_buy_sends_only_one_request`, `LoginViewModelTests.A_second_submission_while_busy_is_ignored`, `ApiClientTests.Idempotency_key_is_sent_on_writes`, `SessionAndConfigurationTests.Idempotency_key_is_reused_until_released` ; R REC06 |
| EF036 Erreurs métier | Must | UC6–UC10 | `ErrorCatalog`, `ViewModelBase.ShowActionErrorAsync` | A `ErrorFormattingAndMappingTests.Insufficient_funds_has_a_clear_message`, `Stale_state_errors_ask_the_screen_to_refresh`, `Every_error_kind_has_a_message_and_a_recovery_action`, `CardDetailViewModelTests.Business_conflict_reloads_the_offers_and_releases_the_key`, `MarketActionsTests.Reservation_conflict_is_explained…` ; R REC07 |
| EF040 Ordre d'achat | Must | UC9 | `OrderEditorViewModel`, `OrderService` | A `OrderEditorViewModelTests.Invalid_threshold_is_rejected_locally…`, `Invalid_quantity_is_rejected_for_a_buy_order`, `Invalid_expiry_is_rejected`, `Valid_buy_order_is_sent_with_a_decimal_threshold…` ; R REC09 |
| EF041 Ordre de vente (cartes éligibles) | Must | UC9 | `OrderEditorViewModel` (exemplaires libres) | A `OrderEditorViewModelTests.Sell_order_without_any_free_copy_shows_the_empty_state` |
| EF042 Liste et états des ordres | Must | UC9 | `OrdersViewModel`, `OrderItemViewModel` | A `OrdersViewModelTests.All_order_states_are_listed_and_distinguished_by_text_and_symbol`, `No_order_shows_the_empty_state` |
| EF043 Modifier / annuler, concurrence | Must | UC9 | `OrdersViewModel.ReportOrderErrorAsync` | A `OrdersViewModelTests.Cancelling_an_order_already_executed_by_the_server_never_announces_a_cancellation`, `Cancellation_requires_confirmation` ; R REC10 |
| EF044 Notification d'exécution | Should | UC9 | `OrdersViewModel.OnExecuted`, `PortfolioViewModel` | A `OrdersViewModelTests.Order_executed_event_refreshes_the_list…`, `PortfolioViewModelTests.Gift_received_and_order_executed_refresh_the_valuation`, `ActivityViewModelTests.Order_executed_event_reloads_the_history` ; R REC09 |
| EF050 Cartes possédées | Must | UC5 | `PortfolioViewModel`, `PositionItemViewModel` | A `PortfolioViewModelTests.Empty_collection_shows_the_empty_state`, `Winning_and_losing_positions_…` ; R REC11 |
| EF051 Valeur totale | Must | UC5 | `PortfolioViewModel.Apply` | A `PortfolioViewModelTests.Winning_and_losing_positions_show_amount_percentage_and_a_non_color_marker` |
| EF052 Coût, valeur, gain, coût nul | Must | UC5 | `PositionItemViewModel` | A `PortfolioViewModelTests.Winning_and_losing_positions_…`, `Missing_or_zero_acquisition_cost_does_not_divide_or_crash` ; R REC11 |
| EF053 Performance globale | Must | UC5 | `PortfolioViewModel.PerformanceText` | A `PortfolioViewModelTests.Winning_and_losing_positions_…` |
| EF054 Historique par carte | Should | UC5 | `ShowHistoryCommand`, `ActivityViewModel` | A `PortfolioViewModelTests.History_shortcut_opens_the_activity_filtered_on_the_card` |
| EF060 Offrir avec confirmation | Must | UC10 | `GiftViewModel`, `GiftService` | A `GiftViewModelTests.Confirmation_names_the_card_and_the_recipient_and_declining_sends_nothing`, `Successful_gift_is_sent_with_a_key_then_the_screen_closes`, `Recipient_is_required`, `Gifting_to_oneself_is_refused_locally` ; R REC12 |
| EF061 Carte engagée non offrable | Must | UC10 | `PortfolioCopy.IsEngaged`, `PickOwnCopyAsync` | A `ErrorFormattingAndMappingTests.Engaged_copies_cannot_be_offered_twice`, `MarketActionsTests.A_copy_already_engaged_cannot_be_sold…`, `Gift_opens_the_gift_screen_only_for_a_free_copy`, `GiftViewModelTests.Unknown_recipient_is_explained…` ; R REC13 |
| EF062 Historique chronologique | Must | UC12 | `ActivityViewModel`, `TransactionItemViewModel` | A `ActivityViewModelTests.Transactions_are_listed_with_type_card_date_status_and_amount` |
| EF063 Événements importants | Should | UC12 | `NotificationItemViewModel`, `OnGiftReceived` | A `ActivityViewModelTests.Notification_can_be_marked_read_and_stays_read` |
| EF064 Marquer comme lu | Could | UC12 | `MarkReadCommand` | A `ActivityViewModelTests.Notification_can_be_marked_read_and_stays_read` |

## 2. Règles métier

| Règle | Mise en œuvre | Preuve |
|---|---|---|
| RM001 Serveur source du cours | `ApplyQuote` affiche valeur + horodatage reçus ; aucun calcul | A `CardDetailViewModelTests.Quote_for_this_card_updates_the_price…` ; I |
| RM002 Rareté fournie | `Card.Rarity` lue telle quelle | A `ErrorFormattingAndMappingTests.Card_with_missing_optional_fields…` ; I |
| RM003 Pas d'engagement simultané | `PortfolioCopy.IsEngaged`, actions masquées/refusées | A `Engaged_copies_cannot_be_offered_twice`, `A_copy_already_engaged_cannot_be_sold…` |
| RM004 Réservation expirée → relire | `OfferItemViewModel.IsReservationExpired`, `OnTick` | A `MarketActionsTests.Expired_reservation_removes_the_confirmation_action…`, `Reservation_event_with_an_inactive_status_reloads_the_offer` ; R REC08 |
| RM005 Réussite = statut final + identifiant | `TransactionReceipt.IsSuccess` | A `Receipt_is_a_success_only_with_…`, `CardDetailViewModelTests.Pending_receipt_is_not_announced_as_a_success` |
| RM006 Idempotence | `IdempotencyKeys`, en-tête | A `Unknown_outcome_keeps_the_same_idempotency_key_on_retry_and_new_key_after_success`, `OrderEditorViewModelTests.Unknown_outcome_keeps_the_screen_open…`, `GiftViewModelTests.Retry_after_an_unknown_outcome_reuses_the_same_key` ; R REC06 |
| RM007 Ordre modifiable selon serveur | `ConditionalOrder.CanModify` | A `OrdersViewModelTests.All_order_states_…` |
| RM008 Exécution côté serveur | Aucun déclenchement local ; l'application ne fait que lire `order.executed` | I (aucune logique de seuil dans le client) ; R REC09 |
| RM009 Cadeau sans prix, bénéficiaire identifié | `GiftRequest(CopyId, RecipientUsername)` | A `GiftViewModelTests.*` |
| RM010 Valorisation du serveur | `PortfolioViewModel.Apply` n'utilise que des valeurs serveur | A `PortfolioViewModelTests.Winning_and_losing_positions_…` |
| RM011 Dates UTC → local | `DateTimeOffset`, `Formatters.LocalDateTime` | I ; R CT09 |
| RM012 Décimal | `decimal` partout, `Formatters.TryParseAmount` | A `Money_formatting_is_exact_with_decimals_and_has_no_float_error`, `Amounts_are_parsed_as_decimal_with_the_device_culture`, `Price_is_read_as_decimal_without_precision_loss` |

## 3. Ergonomie

| Exigence | P | Composant | Preuve |
|---|---|---|---|
| UX001 Navigation cohérente | Must | `AppShell` (5 onglets) | R REC02, CT01 |
| UX002 États chargement/vide/erreur/hors ligne/succès | Must | `ViewModelBase`, `StateOverlay`, `ScreenChrome` | A `CatalogViewModelTests.Empty_result…`, `Server_error_without_data…`, `Network_error_without_data_shows_the_offline_state…`, `Failure_after_content_keeps_…` ; R REC14 |
| UX003 Pas la couleur seule | Must | `Formatters.Direction`, `StatusSymbol`, `RealtimeSymbol` | A `Variation_is_never_conveyed_by_color_alone`, `OrdersViewModelTests.All_order_states_…`, `PortfolioViewModelTests.Winning_and_losing_…` ; R REC11, CT04 |
| UX004 Libellés accessibles, ordre de lecture | Must | `SemanticProperties.*`, `AccessibleDescription` | R CT04 (TalkBack) ; I XAML |
| UX005 Texte agrandi, zones tactiles | Must | styles sans hauteur fixe, boutons ≥ 48 dp | R CT05 |
| UX006 Confirmations | Must | `ConfirmAsync` sur achat, vente, retrait, annulation d'ordre, cadeau | A `Buy_requires_confirmation…`, `Withdrawing_an_offer_requires_confirmation`, `Cancellation_requires_confirmation`, `Confirmation_names_the_card_and_the_recipient…`, `Sell_creates_an_offer_…` (ConfirmCount) |
| UX007 Conserver filtres et position | Should | `CatalogViewModel._loadedOnce` | A `CatalogViewModelTests.Returning_to_the_screen_keeps_the_search_context` |
| UX008 Thème clair/sombre | Could | `AppThemeBinding` | R CT06 |

## 4. Exigences non fonctionnelles

| Exigence | Mise en œuvre | Preuve |
|---|---|---|
| ENF001 Compilation et cible mobile | `net10.0-android`, VS 2026 | R CT10 (génération + lancement émulateur) |
| ENF002 Fil d'interface libre | `async/await` partout, `ConfigureAwait(false)` dans l'infrastructure, événements ramenés par `IUiDispatcher` | I ; R CT11 |
| ENF003 Retour < 300 ms ; écran < 3 s | États `Loading` immédiats, cache en mémoire | R CT11 (chronométrage) |
| ENF004 Événement de cours < 2 s | Application directe sur le fil d'interface | R REC03 (chronométrage) |
| ENF005 Résilience | Erreurs typées, états Offline/Error, mappage tolérant | A `ApiClientTests.Timeout_…`, `Network_failure_…`, `Invalid_json_response_…`, `CatalogViewModelTests.Network_error_without_data_…` ; R REC14 |
| ENF006 Séparation en couches | `Core` / `App`, interfaces | I (dépendances de projet : `Core` ne référence pas MAUI) |
| ENF007 Tests unitaires de la logique | 120 méthodes de test | A (cette suite) |
| ENF008 Observabilité sans secret | `ILogger`, corrélation, filtrage | A `ApiClientTests.Logs_never_contain_tokens_or_passwords` |
| ENF009 Textes centralisés, formats locaux | `Strings`, `{loc:T}`, `CultureInfo.CurrentCulture` | A `Amounts_are_parsed_as_decimal_with_the_device_culture` ; I |
| ENF010 Abonnements suspendus | `OnDisappearing`, `SessionCoordinator.OnBackgroundAsync`, `ITicker.Stop` | A `Subscriptions_exist_only_while_the_screen_is_visible`, `Leaving_the_screen_removes_subscriptions_and_stops_the_ticker`, `SessionCoordinatorTests.Background_stops_the_stream_…` |
| ENF011 Qualité du dépôt | `.gitignore`, aucune URL privée ni secret | I (revue CT12) ; R CT12 |
| ENF012 Documentation | README + `docs/` | I |

## 5. Sécurité (section 12)

| Exigence | Preuve |
|---|---|
| HTTPS uniquement hors local documenté | A `SessionAndConfigurationTests.Only_https_is_accepted_except_for_an_explicitly_allowed_local_host`, `Default_configuration_uses_https_and_contains_no_secret` |
| Pas de secret journalisé | A `ApiClientTests.Logs_never_contain_tokens_or_passwords` |
| Cache isolé / nettoyé | A `Cache_is_isolated_per_account`, `Cache_without_account_stores_nothing`, `Logout_removes_tokens_clears_the_private_cache_and_notifies_once` |
| Messages sans détail interne | A `Technical_server_messages_are_never_shown_to_the_user`, `CardDetailViewModelTests.Server_error_alert_never_shows_the_technical_message` |
| URL non construite par concaténation non validée | I `QueryBuilder` (encodage des paramètres), identifiants `Guid` typés dans les chemins |

## 6. Couverture des critères de recette bloquants (14.3)

| Critère bloquant | Réponse |
|---|---|
| Démarrage / connexion / perte systématique de session | REC01, REC15 + tests de session |
| Opération envoyable plusieurs fois par une action | `Double_tap_on_buy_sends_only_one_request`, idempotence |
| Prix « temps réel » sans indication de coupure | `Lost_stream_marks_…` |
| Carte vendue/réservée/offerte malgré un état incompatible | `PortfolioCopy.IsEngaged` + tests marché |
| Secret dans dépôt / journal / stockage non sécurisé | Tests de journalisation, stockage sécurisé, revue CT12 |
| Parcours Must sans preuve | Ce document |
