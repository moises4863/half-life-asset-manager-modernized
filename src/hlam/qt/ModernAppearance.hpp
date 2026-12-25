#pragma once

// Native Qt appearance selection: does not change the original widget layout.
#include <QApplication>
#include <QFile>
#include <QPalette>
#include <QStyleHints>
#include <QtGlobal>

namespace qt::appearance
{
inline const QString Dark = QStringLiteral("builtin:dark");
inline const QString Light = QStringLiteral("builtin:light");
inline const QString System = QStringLiteral("builtin:system");

inline QString Normalize(const QString& selection)
{
    if (selection == "builtin:graphite") return Dark;
    if (selection.isEmpty()) return System;
    return selection;
}

inline void Apply(QApplication* app, const QString& selection)
{
    const auto theme = Normalize(selection);
    app->setStyleSheet({});
#if QT_VERSION >= QT_VERSION_CHECK(6, 8, 0)
    auto hints = app->styleHints();
    if (theme == Dark) hints->setColorScheme(Qt::ColorScheme::Dark);
    else if (theme == Light) hints->setColorScheme(Qt::ColorScheme::Light);
    else hints->unsetColorScheme();
#else
    // Older Qt versions lack native color scheme overrides; use a palette fallback.
    static const QPalette native = app->palette();
    auto palette = native;
    if (theme == Dark || theme == Light)
    {
        const bool dark = theme == Dark;
        const QColor window(dark ? "#252525" : "#F0F0F0");
        const QColor base(dark ? "#1D1D1D" : "#FFFFFF");
        const QColor text(dark ? "#EEEEEE" : "#202020");
        for (auto role : {QPalette::Window, QPalette::Button}) palette.setColor(role, window);
        palette.setColor(QPalette::Base, base);
        for (auto role : {QPalette::Text, QPalette::WindowText, QPalette::ButtonText}) palette.setColor(role, text);
    }
    app->setPalette(palette);
#endif
    // Retain compatibility with previously saved third-party/custom QSS paths.
    if (theme != Dark && theme != Light && theme != System)
    {
        QFile file(theme);
        if (file.open(QIODevice::ReadOnly | QIODevice::Text))
            app->setStyleSheet(QString::fromUtf8(file.readAll()));
    }
}
}
