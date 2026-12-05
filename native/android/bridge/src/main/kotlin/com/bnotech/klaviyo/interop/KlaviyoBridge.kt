package com.bnotech.klaviyo.interop

import android.content.Context
import android.content.Intent
import com.google.firebase.messaging.RemoteMessage
import com.klaviyo.analytics.Klaviyo
import com.klaviyo.analytics.model.Event
import com.klaviyo.analytics.model.EventMetric
import com.klaviyo.analytics.model.Profile
import com.klaviyo.analytics.model.ProfileKey
import com.klaviyo.analytics.model.Subscription
import com.klaviyo.location.registerGeofencing
import com.klaviyo.location.unregisterGeofencing
import com.klaviyo.pushFcm.KlaviyoNotification
import com.klaviyo.pushFcm.KlaviyoRemoteMessage.isKlaviyoMessage
import com.klaviyo.pushFcm.KlaviyoRemoteMessage.isKlaviyoNotification
import com.klaviyo.pushFcm.KlaviyoRemoteMessage.keyValuePairs
import java.io.Serializable
import org.json.JSONArray
import org.json.JSONObject

object KlaviyoBridge {
    @JvmStatic fun registerGeofencing() { Klaviyo.registerGeofencing() }
    @JvmStatic fun unregisterGeofencing() { Klaviyo.unregisterGeofencing() }

    @JvmStatic fun registerDeepLinkHandler(handler: LinkCallback) {
        Klaviyo.registerDeepLinkHandler { handler.onLink(it.toString()) }
    }

    @JvmStatic fun handleTrackingLink(url: String): Boolean = Klaviyo.handleUniversalTrackingLink(url)
    @JvmStatic fun getNotificationLink(intent: Intent): String? = Klaviyo.getKlaviyoDeepLink(intent)?.toString()

    @JvmStatic fun getPushToken(): String? = Klaviyo.getPushToken()
    @JvmStatic fun setPushToken(token: String) { Klaviyo.setPushToken(token) }
    @JvmStatic fun isKlaviyoMessage(message: RemoteMessage): Boolean = message.isKlaviyoMessage
    @JvmStatic fun isKlaviyoNotification(message: RemoteMessage): Boolean = message.isKlaviyoNotification
    @JvmStatic fun getCustomData(message: RemoteMessage): Map<String, String>? =
        if (message.isKlaviyoMessage) message.keyValuePairs else null
    @JvmStatic fun displayNotification(context: Context, message: RemoteMessage): Boolean =
        message.isKlaviyoMessage && message.isKlaviyoNotification &&
            KlaviyoNotification(message).displayNotification(context)

    @JvmStatic fun isKlaviyoNotificationIntent(intent: Intent): Boolean = Klaviyo.isKlaviyoNotificationIntent(intent)
    @JvmStatic fun handlePush(intent: Intent) { Klaviyo.handlePush(intent) }

    @JvmStatic
    fun registerForLifecycleCallbacks(context: Context) {
        Klaviyo.registerForLifecycleCallbacks(context.applicationContext)
    }

    fun interface LinkCallback {
        fun onLink(url: String)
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

    @JvmStatic
    fun identifyProfile(json: String) {
        val fields = JSONObject(json)
        val profile = Profile()
            .setEmail(fields.string("email"))
            .setPhoneNumber(fields.string("phoneNumber"))
            .setExternalId(fields.string("externalId"))
        fields.profileProperties { key, value -> profile.setProperty(key, value) }
        Klaviyo.setProfile(profile)
    }

    @JvmStatic
    fun updateProfile(json: String) {
        val fields = JSONObject(json)
        fields.string("email")?.let { Klaviyo.setEmail(it) }
        fields.string("phoneNumber")?.let { Klaviyo.setPhoneNumber(it) }
        fields.string("externalId")?.let { Klaviyo.setExternalId(it) }
        fields.profileProperties { key, value -> Klaviyo.setProfileAttribute(key, value) }
    }

    @JvmStatic
    fun resetProfile() {
        Klaviyo.resetProfile()
    }

    @JvmStatic
    fun getEmail(): String? = Klaviyo.getEmail()

    @JvmStatic
    fun getPhoneNumber(): String? = Klaviyo.getPhoneNumber()

    @JvmStatic
    fun getExternalId(): String? = Klaviyo.getExternalId()

    @JvmStatic
    fun trackEventPayload(json: String) {
        val fields = JSONObject(json)
        val metric = if (!fields.has("metric")) EventMetric.CUSTOM(fields.getString("name"))
        else when (fields.getInt("metric")) {
            1 -> EventMetric.OPENED_APP
            2 -> EventMetric.VIEWED_PRODUCT
            3 -> EventMetric.ADDED_TO_CART
            4 -> EventMetric.STARTED_CHECKOUT
            else -> error("Unknown managed Klaviyo metric")
        }
        val event = Event(metric)
            .setValue(if (fields.has("value")) fields.getDouble("value") else null)
            .setValueCurrency(fields.string("currency"))
            .setUniqueId(fields.string("uniqueId"))
        fields.optJSONObject("properties")?.let { properties ->
            properties.keys().forEach { key -> event.setProperty(key, serializable(properties.get(key))) }
        }
        Klaviyo.createEvent(event)
    }

    @JvmStatic
    fun subscribe(json: String) {
        val fields = JSONObject(json)
        val listId = fields.getString("listId")
        val source = fields.string("customSource")
        val channels = if (fields.has("channels")) fields.getJSONObject("channels") else null
        val subscription = if (channels == null) {
            Subscription.allAvailableMarketing(listId, source)
        } else {
            Subscription(listId, Subscription.Channels(
                email = channels.flags("email", Subscription.Channels.Email.MARKETING, Subscription.Channels.Email.OPEN_TRACKING),
                sms = channels.flags("sms", Subscription.Channels.Messaging.MARKETING, Subscription.Channels.Messaging.TRANSACTIONAL),
                whatsapp = channels.flags("whatsapp", Subscription.Channels.Messaging.MARKETING, Subscription.Channels.Messaging.TRANSACTIONAL)
            ), source)
        }
        Klaviyo.createSubscription(subscription)
    }

    private fun JSONObject.string(key: String) = if (has(key)) getString(key) else null

    private fun <T> JSONObject.flags(key: String, first: T, second: T): Set<T>? =
        if (!has(key)) null else buildSet {
            val flags = getInt(key)
            if ((flags and 1) != 0) add(first)
            if ((flags and 2) != 0) add(second)
        }

    private fun JSONObject.profileProperties(put: (ProfileKey, Serializable) -> Unit) {
        val named = mapOf("firstName" to ProfileKey.FIRST_NAME, "lastName" to ProfileKey.LAST_NAME,
            "organization" to ProfileKey.ORGANIZATION, "title" to ProfileKey.TITLE, "image" to ProfileKey.IMAGE)
        val location = mapOf("address1" to ProfileKey.ADDRESS1, "address2" to ProfileKey.ADDRESS2,
            "city" to ProfileKey.CITY, "country" to ProfileKey.COUNTRY, "latitude" to ProfileKey.LATITUDE,
            "longitude" to ProfileKey.LONGITUDE, "region" to ProfileKey.REGION, "zip" to ProfileKey.ZIP,
            "timezone" to ProfileKey.TIMEZONE)
        named.forEach { (name, key) -> if (has(name)) serializable(get(name))?.let { put(key, it) } }
        optJSONObject("location")?.let { fields ->
            location.forEach { (name, key) -> if (fields.has(name)) serializable(fields.get(name))?.let { put(key, it) } }
        }
        optJSONObject("properties")?.let { properties ->
            properties.keys().forEach { name ->
                serializable(properties.get(name))?.let { put(ProfileKey.CUSTOM(name), it) }
            }
        }
    }

    private fun serializable(value: Any): Serializable? = when (value) {
        JSONObject.NULL -> null
        is JSONObject -> LinkedHashMap<String, Serializable?>().apply {
            value.keys().forEach { key -> put(key, serializable(value.get(key))) }
        }
        is JSONArray -> ArrayList<Serializable?>().apply {
            for (index in 0 until value.length()) add(serializable(value.get(index)))
        }
        is Serializable -> value
        else -> error("Unsupported Klaviyo property type")
    }
}
