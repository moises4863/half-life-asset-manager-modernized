#include <cassert>

#include <QFileDialog>
#include "qt/ModernAppearance.hpp"

#include "settings/ApplicationSettings.hpp"

#include "application/AssetManager.hpp"
#include "ui/options/OptionsPageGeneral.hpp"
#include "ui/options/OptionsPageStyle.hpp"

const QString OptionsPageStyleId{QStringLiteral("B.Style")};

OptionsPageStyle::OptionsPageStyle(const std::shared_ptr<ApplicationSettings>& applicationSettings)
	: _applicationSettings(applicationSettings)
{
	assert(_applicationSettings);

	SetCategory(QString{OptionsPageGeneralCategory});
	SetCategoryTitle("General");
	SetId(QString{OptionsPageStyleId});
	SetPageTitle("Style");
	SetWidgetFactory([this](AssetManager* application)
		{
			return new OptionsPageStyleWidget(application, _applicationSettings.get());
		});
}

OptionsPageStyle::~OptionsPageStyle() = default;

OptionsPageStyleWidget::OptionsPageStyleWidget(AssetManager* application, ApplicationSettings* applicationSettings)
	: _application(application)
	, _applicationSettings(applicationSettings)
{
	_ui.setupUi(this);

	using namespace qt::appearance;
	_ui.Theme->addItem("Dark", Dark);
	_ui.Theme->addItem("Light", Light);
	_ui.Theme->addItem("System (follow Windows)", System);
	_ui.Theme->addItem("Custom style sheet", QStringLiteral("custom"));
	const auto saved = Normalize(_applicationSettings->GetStylePath());
	const int index = _ui.Theme->findData(saved);
	_ui.Theme->setCurrentIndex(index >= 0 ? index : 3);
	if (index < 0) _ui.CurrentStyle->setText(saved);
	auto updateCustom = [this] {
		const bool custom = _ui.Theme->currentData().toString() == "custom";
		_ui.CurrentStyle->setEnabled(custom);
		_ui.BrowseStyle->setEnabled(custom);
	};
	connect(_ui.Theme, qOverload<int>(&QComboBox::currentIndexChanged), this, updateCustom);
	updateCustom();

	connect(_ui.BrowseStyle, &QPushButton::clicked, this, &OptionsPageStyleWidget::OnBrowseStyle);
}

OptionsPageStyleWidget::~OptionsPageStyleWidget() = default;

void OptionsPageStyleWidget::ApplyChanges()
{
	const auto choice = _ui.Theme->currentData().toString();
	_applicationSettings->SetStylePath(choice == "custom" ? _ui.CurrentStyle->text() : choice);
}

void OptionsPageStyleWidget::OnBrowseStyle()
{
	const QString fileName{QFileDialog::getOpenFileName(this, "Select style sheet", _ui.CurrentStyle->text(), "Qt Style Sheets (*.qss);;All Files (*.*)")};

	if (!fileName.isEmpty())
	{
		_ui.CurrentStyle->setText(fileName);
	}
}
