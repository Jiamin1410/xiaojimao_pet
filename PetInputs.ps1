# Build the application and the integration tests from the same runtime sources.
& (Join-Path $PSScriptRoot 'DiningInputs.ps1')
@(
    'Pet.cs','PetController.cs','PetChrome.cs','PetPlay.cs','Play\*.cs','Play\Runner\*.cs',
    'DesktopPopup.cs','DesktopCall.cs','PetKitchen.cs','PetKitchenWindow.cs',
    'PetFood.cs','MealMotion.cs','MealEffects.cs','FoodDrag.cs','DiningLive.cs',
    'FoodCatalog.cs','Pantry.cs','FoodBook.cs','FoodPicnic.cs',
    'PetTravel.cs','TravelBook.cs','TreasureIcon.cs','Expedition.cs',
    'AssetManager.cs','AnimationController.cs','SpriteRenderer.cs','PetAttributes.cs',
    'Personality.cs','PersonalityCard.cs','PetBehaviorController.cs','MouseInteractionController.cs'
)
