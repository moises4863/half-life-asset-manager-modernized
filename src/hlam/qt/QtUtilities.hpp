#pragma once

#include <utility>

#include <QAction>
#include <QBoxLayout>
#include <QKeySequence>
#include <QMenu>
#include <QString>
#include <QWidget>

namespace qt
{
// Explicit signal connection works consistently across the Qt 5/6 menu overloads.
template<class Context, class Slot>
QAction* AddMenuAction(QMenu* menu, const QString& text, Context* context, Slot&& slot,
    const QKeySequence& shortcut = {})
{
    auto action = menu->addAction(text);
    action->setShortcut(shortcut);
    QObject::connect(action, &QAction::triggered, context, std::forward<Slot>(slot));
    return action;
}

// On Linux executables don't have an extension so we can't filter for them.
#ifdef WIN32
const inline QString ExeFilter{ QStringLiteral("Executable Files (*.exe);;All Files (*.*)") };
#else
const inline QString ExeFilter{ QStringLiteral("All Files (*)") };
#endif

bool LaunchDefaultProgram(const QString& fileName);

QString GetImagesFileFilter();

QString GetSeparatedImagesFileFilter();

inline QBoxLayout::Direction GetDirectionForDockArea(Qt::DockWidgetArea area)
{
	switch (area)
	{
	case Qt::DockWidgetArea::TopDockWidgetArea:
	case Qt::DockWidgetArea::BottomDockWidgetArea:
		return QBoxLayout::Direction::LeftToRight;

	default:
		return QBoxLayout::Direction::TopToBottom;
	}
}

inline Qt::Orientation GetOrientationForDockArea(Qt::DockWidgetArea area)
{
	switch (area)
	{
	case Qt::DockWidgetArea::TopDockWidgetArea:
	case Qt::DockWidgetArea::BottomDockWidgetArea:
		return Qt::Orientation::Horizontal;

	default:
		return Qt::Orientation::Vertical;
	}
}

inline void TrySetBoxLayoutDirection(QWidget* widget, QBoxLayout::Direction direction)
{
	if (!widget)
	{
		return;
	}

	if (auto layout = qobject_cast<QBoxLayout*>(widget->layout()); layout)
	{
		layout->setDirection(direction);
	}
}
}
