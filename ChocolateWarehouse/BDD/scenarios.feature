# Scenariusze są specyfikacją BDD (Given–When–Then).
# Nie są jeszcze podłączone do runnera SpecFlow/Reqnroll.

Feature: Zarządzanie zapasami i zamówieniami ChocolateWarehouse

  Scenario: Poprawne zamówienie przenosi ilość z magazynu centralnego do sklepu
    Given magazyn centralny posiada 100 sztuk produktu
    And sklep Warszawa jest aktywny
    When sklep Warszawa składa zamówienie na 30 sztuk produktu
    Then zamówienie zostaje zapisane jako złożone
    And magazyn centralny posiada 70 sztuk produktu
    And magazyn sklepu Warszawa posiada 30 sztuk produktu
    And historia zawiera zmianę -30 w magazynie centralnym

  Scenario: Zamówienie większej ilości niż dostępna zostaje odrzucone
    Given magazyn centralny posiada 10 sztuk produktu
    When sklep składa zamówienie na 20 sztuk produktu
    Then zamówienie zostaje odrzucone
    And stan magazynu centralnego pozostaje równy 10
    And magazyn sklepu nie zostaje zmieniony
    And historia magazynowa nie otrzymuje nowego wpisu

  Scenario: Błąd podczas zapisu pozycji zamówienia wycofuje całą transakcję
    Given zamówienie zawiera dwa różne produkty
    And zapis drugiej pozycji kończy się błędem bazy danych
    When aplikacja próbuje zatwierdzić zamówienie
    Then transakcja zostaje wycofana
    And oba stany centralne pozostają niezmienione
    And nie powstaje zamówienie ani wpisy historii

  Scenario: Sklep anuluje własne zamówienie
    Given sklep Warszawa posiada aktywne zamówienie na 20 sztuk produktu
    When sklep Warszawa anuluje swoje zamówienie
    Then status zamówienia zmienia się na anulowane
    And stan sklepu zmniejsza się o 20 sztuk
    And stan magazynu centralnego zwiększa się o 20 sztuk

  Scenario: Sklep nie może anulować zamówienia innego sklepu
    Given sklep Warszawa posiada aktywne zamówienie
    When sklep Kraków próbuje anulować zamówienie Warszawy
    Then operacja zostaje odrzucona
    And zamówienie Warszawy pozostaje aktywne
    And stany obu magazynów pozostają niezmienione

  Scenario: Sklep widzi wyłącznie własny magazyn i własne zamówienia
    Given istnieją sklepy Warszawa i Kraków
    And oba sklepy posiadają własne zamówienia
    When użytkownik Warszawy loguje się do aplikacji
    Then widzi wyłącznie magazyn Warszawy
    And widzi wyłącznie zamówienia Warszawy
    And nie może otworzyć panelu magazynu centralnego

  Scenario: Niski stan jest wyznaczany według progu konkretnego sklepu
    Given sklep Warszawa ma 8 sztuk produktu i minimum 10
    And sklep Kraków ma 8 sztuk produktu i minimum 5
    When oba sklepy otwierają własny magazyn
    Then Warszawa widzi oznaczenie niskiego stanu
    And Kraków nie widzi oznaczenia niskiego stanu
