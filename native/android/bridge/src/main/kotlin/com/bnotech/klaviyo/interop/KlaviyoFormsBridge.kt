package com.bnotech.klaviyo.interop

import com.klaviyo.analytics.AuthTokenProvider
import com.klaviyo.analytics.Klaviyo
import com.klaviyo.forms.FormLifecycleEvent
import com.klaviyo.forms.InAppFormsConfig
import com.klaviyo.forms.registerForInAppForms
import com.klaviyo.forms.registerFormLifecycleHandler
import com.klaviyo.forms.unregisterFromInAppForms
import com.klaviyo.forms.unregisterFormLifecycleHandler
import java.net.SocketException
import java.util.concurrent.CancellationException

fun interface FormsTokenCompletion {
    fun complete(token: String?, failure: Int)
}

fun interface FormsTokenProvider {
    fun request(completion: FormsTokenCompletion)
}

fun interface FormsLifecycleHandler {
    fun onEvent(kind: Int, id: String, name: String, buttonLabel: String?, url: String?)
}

object KlaviyoFormsBridge {
    @JvmStatic
    fun register(useDefault: Boolean, seconds: Int) {
        if (useDefault) Klaviyo.registerForInAppForms()
        else Klaviyo.registerForInAppForms(InAppFormsConfig(seconds))
    }

    @JvmStatic
    fun unregister() {
        Klaviyo.unregisterFromInAppForms()
    }

    @JvmStatic
    fun setTokenProvider(provider: FormsTokenProvider?) {
        if (provider == null) {
            Klaviyo.unregisterAuthTokenProvider()
        } else {
            Klaviyo.registerAuthTokenProvider(AuthTokenProvider { callback ->
                provider.request { token, failure ->
                    if (token != null) {
                        callback.onSuccess(token)
                    } else {
                        callback.onFailure(when (failure) {
                            2 -> SocketException("Klaviyo token endpoint is unreachable.")
                            3 -> CancellationException("Klaviyo token request was cancelled.")
                            else -> IllegalStateException("Klaviyo token request did not succeed.")
                        })
                    }
                }
            })
        }
    }

    @JvmStatic
    fun setLifecycleHandler(handler: FormsLifecycleHandler?) {
        if (handler == null) {
            Klaviyo.unregisterFormLifecycleHandler()
        } else {
            Klaviyo.registerFormLifecycleHandler { event ->
                when (event) {
                    is FormLifecycleEvent.FormShown -> handler.onEvent(0, event.formId, event.formName, null, null)
                    is FormLifecycleEvent.FormDismissed -> handler.onEvent(1, event.formId, event.formName, null, null)
                    is FormLifecycleEvent.FormCtaClicked ->
                        handler.onEvent(2, event.formId, event.formName, event.buttonLabel, event.deepLinkUrl.toString())
                }
            }
        }
    }
}
