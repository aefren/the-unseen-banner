// The Unseen Banner — smoke test for phase 0.2.
// ES3 only: Chromium 48, no let/const, no arrows, no template literals.
// Proves the JS was injected by calling back into Squirrel once connected.

var UnseenBannerConnection = function ()
{
	this.mSQHandle = null;
};

UnseenBannerConnection.prototype.onConnection = function (_handle)
{
	this.mSQHandle = _handle;
	SQ.call(this.mSQHandle, "onJSLoaded");
};

// Squirrel decides whether and what to open (JSConnection.startCompanion); this only
// reaches the engine's openURL, which hands the link to the Windows shell. Called
// directly rather than through the global openURL() of screens.js, so it does not
// depend on that helper keeping its name.
UnseenBannerConnection.prototype.openLink = function (_url)
{
	if (typeof _url !== "string" || _url.length === 0) return;
	engine.call("openURL", _url);
};

UnseenBannerConnection.prototype.onDisconnection = function ()
{
	this.mSQHandle = null;
};

registerScreen("UnseenBannerConnection", new UnseenBannerConnection());
