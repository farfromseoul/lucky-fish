import SwiftUI

@main
struct PenguinDashApp: App {
    @State private var runtime = GameRuntime()

    var body: some Scene {
        WindowGroup {
            RootView()
                .environment(runtime)
                .statusBarHidden(true)
                .persistentSystemOverlays(.hidden)
        }
    }
}
