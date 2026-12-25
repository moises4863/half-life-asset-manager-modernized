# Rendering regression notes

Some custom GoldSource MDL models appeared black when Wireframe Overlay was off. The production fix clears the OpenGL texture binding after the solid draw pass. Driver internals are not established; this was verified on a local test system.

The high-DPI correction uses physical framebuffer pixel dimensions for glViewport while preserving logical coordinates for the camera and overlays. Transparent screenshot FBOs also use physical dimensions.

The opt-in HLAM_CAPTURE_FRAME and HLAM_CAPTURE_UI environment variables save local diagnostics and cause the application to exit after capture. They are not enabled during a normal launch. No private models, local configuration or diagnostic screenshots are distributed.

The original and modernized interfaces were tested on Windows x64. Additional drivers and the wider set of editing, fullscreen and export workflows remain to be tested.
