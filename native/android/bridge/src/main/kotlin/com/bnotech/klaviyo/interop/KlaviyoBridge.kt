package com.bnotech.klaviyo.interop

import android.content.Context
import com.klaviyo.analytics.Klaviyo
import com.klaviyo.analytics.model.EventMetric

object KlaviyoBridge {
    @JvmStatic
    fun registerForLifecycleCallbacks(context: Context) {
        Klaviyo.registerForLifecycleCallbacks(context.applicationContext)
    }

    @JvmStatic
    fun initialize(context: Context, siteId: String) {
        Klaviyo.initialize(siteId, context.applicationContext)
    }

    @JvmStatic
    fun identifyEmail(email: String) {
        Klaviyo.setEmail(email)
    }

    @JvmStatic
    fun trackEvent(name: String) {
        Klaviyo.createEvent(EventMetric.CUSTOM(name))
    }
}
